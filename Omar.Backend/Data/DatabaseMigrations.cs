using System;
using System.Data.SQLite;
using System.Collections.Generic;

namespace Omar.Backend.Data
{
    internal static class DatabaseMigrations
    {
        private static void EnsureColumn(SQLiteConnection connection, string tableName, string columnName, string definition)
        {
            if (ColumnExists(connection, tableName, columnName)) return;
            Execute(connection, "ALTER TABLE " + tableName + " ADD COLUMN " + columnName + " " + definition + ";");
        }

        private static bool ColumnExists(SQLiteConnection connection, string tableName, string columnName)
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA table_info(" + tableName + ");";
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (string.Equals(Convert.ToString(reader["name"]), columnName, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }
            return false;
        }

        private sealed class LegacyLocation
        {
            public long LocationId;
            public string Code;
            public string Name;
            public string LocationType;
            public string VehicleReferenceId;
            public long IsActive;
        }

        private static void RebuildInventoryLocation(SQLiteConnection connection)
        {
            Execute(connection, "DROP TABLE IF EXISTS InventoryLocation_V3_New;");
            Execute(connection, "DROP TABLE IF EXISTS InventoryLocation_V3_Old;");

            var locations = new List<LegacyLocation>();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT LocationId,Code,Name,LocationType,VehicleReferenceId,IsActive FROM InventoryLocation;";
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        locations.Add(new LegacyLocation
                        {
                            LocationId = Convert.ToInt64(reader["LocationId"]),
                            Code = Convert.ToString(reader["Code"]),
                            Name = Convert.ToString(reader["Name"]),
                            LocationType = Convert.ToString(reader["LocationType"]),
                            VehicleReferenceId = reader["VehicleReferenceId"] == DBNull.Value ? null : Convert.ToString(reader["VehicleReferenceId"]),
                            IsActive = Convert.ToInt64(reader["IsActive"])
                        });
                    }
                }
            }

            Execute(connection, "CREATE TABLE InventoryLocation_V3_New (LocationId INTEGER PRIMARY KEY AUTOINCREMENT, Code TEXT NOT NULL COLLATE NOCASE, Name TEXT NOT NULL, LocationType TEXT NOT NULL CHECK(LocationType IN ('WAREHOUSE','VEHICLE')), VehicleReferenceId INTEGER NULL, IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0,1)), UNIQUE(Code), FOREIGN KEY(VehicleReferenceId) REFERENCES Vehicle(VehicleId) ON UPDATE CASCADE ON DELETE RESTRICT);");

            foreach (var location in locations)
            {
                long? vehicleId = null;
                long parsed;
                if (!string.IsNullOrWhiteSpace(location.VehicleReferenceId) &&
                    long.TryParse(location.VehicleReferenceId, out parsed))
                {
                    using (var findVehicle = connection.CreateCommand())
                    {
                        findVehicle.CommandText = "SELECT COUNT(*) FROM Vehicle WHERE VehicleId=@id;";
                        findVehicle.Parameters.AddWithValue("@id", parsed);
                        if (Convert.ToInt64(findVehicle.ExecuteScalar()) == 1)
                            vehicleId = parsed;
                    }
                }

                using (var insert = connection.CreateCommand())
                {
                    insert.CommandText = "INSERT INTO InventoryLocation_V3_New(LocationId,Code,Name,LocationType,VehicleReferenceId,IsActive) VALUES(@id,@code,@name,@type,@vehicle,@active);";
                    insert.Parameters.AddWithValue("@id", location.LocationId);
                    insert.Parameters.AddWithValue("@code", location.Code);
                    insert.Parameters.AddWithValue("@name", location.Name);
                    insert.Parameters.AddWithValue("@type", location.LocationType);
                    insert.Parameters.AddWithValue("@vehicle", vehicleId.HasValue ? (object)vehicleId.Value : DBNull.Value);
                    insert.Parameters.AddWithValue("@active", location.IsActive);
                    insert.ExecuteNonQuery();
                }
            }

            Execute(connection, "DROP TABLE IF EXISTS InventoryLocation_V3_Old;");
            Execute(connection, "DROP TABLE InventoryLocation;");
            Execute(connection, "ALTER TABLE InventoryLocation_V3_New RENAME TO InventoryLocation;");
            Execute(connection, "UPDATE sqlite_sequence SET seq=(SELECT MAX(LocationId) FROM InventoryLocation) WHERE name='InventoryLocation';");
        }

        private static void RebuildInventoryEvent(SQLiteConnection connection)
        {
            Execute(connection, "DROP TABLE IF EXISTS InventoryEvent_V3_New;");
            Execute(connection, "CREATE TABLE InventoryEvent_V3_New (InventoryEventId INTEGER PRIMARY KEY AUTOINCREMENT, ProductId INTEGER NOT NULL, SequenceNumber INTEGER NOT NULL, EventType TEXT NOT NULL, MovementType TEXT NOT NULL, Quantity INTEGER NOT NULL CHECK(Quantity >= 0), UnitCostPiasters INTEGER NOT NULL CHECK(UnitCostPiasters >= 0), SourceLocationId INTEGER NULL, DestinationLocationId INTEGER NULL, OperationalDateKey TEXT NULL, ReferenceType TEXT NOT NULL, ReferenceId TEXT NOT NULL, OriginalInventoryEventId INTEGER NULL, IsReversal INTEGER NOT NULL DEFAULT 0 CHECK(IsReversal IN (0,1)), EventAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, BalanceAfterQuantity INTEGER NOT NULL CHECK(BalanceAfterQuantity >= 0), FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(SourceLocationId) REFERENCES InventoryLocation(LocationId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(DestinationLocationId) REFERENCES InventoryLocation(LocationId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(OriginalInventoryEventId) REFERENCES InventoryEvent_V3_New(InventoryEventId) ON UPDATE CASCADE ON DELETE RESTRICT);");

            Execute(connection, "INSERT INTO InventoryEvent_V3_New(InventoryEventId,ProductId,SequenceNumber,EventType,MovementType,Quantity,UnitCostPiasters,SourceLocationId,DestinationLocationId,OperationalDateKey,ReferenceType,ReferenceId,OriginalInventoryEventId,IsReversal,EventAtUtc,CreatedAtUtc,BalanceAfterQuantity) SELECT InventoryEventId,ProductId,SequenceNumber,CASE WHEN MovementType IN ('OPENING','RECEIPT','TRANSFER','LOAD','SALE','CUSTOMER_RETURN','VEHICLE_RETURN','DAMAGE','LOSS','GAIN','ADJUSTMENT','REVERSAL') THEN MovementType ELSE CASE WHEN EventType='ISSUE' THEN 'SALE' ELSE 'ADJUSTMENT' END END,CASE WHEN MovementType IN ('OPENING','RECEIPT','TRANSFER','LOAD','SALE','CUSTOMER_RETURN','VEHICLE_RETURN','DAMAGE','LOSS','GAIN','ADJUSTMENT','REVERSAL') THEN MovementType ELSE CASE WHEN EventType='ISSUE' THEN 'SALE' ELSE 'ADJUSTMENT' END END,Quantity,UnitCostPiasters,SourceLocationId,DestinationLocationId,OperationalDateKey,ReferenceType,ReferenceId,OriginalInventoryEventId,IsReversal,EventAtUtc,CreatedAtUtc,COALESCE((SELECT SUM(ib.Quantity) FROM InventoryBalance ib WHERE ib.ProductId=InventoryEvent.ProductId),0) FROM InventoryEvent;");

            Execute(connection, "DROP TABLE IF EXISTS InventoryEvent_V2_Old;");
            Execute(connection, "DROP TABLE InventoryEvent;");
            Execute(connection, "ALTER TABLE InventoryEvent_V3_New RENAME TO InventoryEvent;");

            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS UX_InventoryEvent_SequenceNumber ON InventoryEvent(SequenceNumber);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_InventoryEvent_Product ON InventoryEvent(ProductId);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_InventoryEvent_ProductLocation ON InventoryEvent(ProductId,DestinationLocationId,SourceLocationId);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_InventoryEvent_Sequence ON InventoryEvent(SequenceNumber);");
            Execute(connection, "UPDATE sqlite_sequence SET seq=(SELECT MAX(InventoryEventId) FROM InventoryEvent) WHERE name='InventoryEvent';");
        }

        public static void MigrateToVersion3(SQLiteConnection connection)
        {
            Execute(connection, "DROP TRIGGER IF EXISTS TR_InventoryEvent_InvalidTransfer;");

            EnsureColumn(connection, "Product", "OriginalUnit", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn(connection, "Product", "DisplayUnit", "TEXT NOT NULL DEFAULT ''");
            EnsureColumn(connection, "Product", "PurchasePricePiasters", "INTEGER NOT NULL DEFAULT 0 CHECK(PurchasePricePiasters >= 0)");
            EnsureColumn(connection, "Product", "SalePricePiasters", "INTEGER NOT NULL DEFAULT 0 CHECK(SalePricePiasters >= 0)");
            EnsureColumn(connection, "Product", "UpdatedAtUtc", "TEXT NOT NULL DEFAULT '1970-01-01T00:00:00Z'");
            Execute(connection, "UPDATE Product SET UpdatedAtUtc=CURRENT_TIMESTAMP WHERE UpdatedAtUtc='1970-01-01T00:00:00Z';");

            EnsureColumn(connection, "Customer", "Phone", "TEXT NULL");
            EnsureColumn(connection, "Customer", "Address", "TEXT NULL");

            Execute(connection, "CREATE TABLE IF NOT EXISTS Vehicle (VehicleId INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0,1)), CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, UpdatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS Driver (DriverId INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0,1)), CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, UpdatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);");

            RebuildInventoryLocation(connection);
            RebuildInventoryEvent(connection);

            Execute(connection, "CREATE TABLE IF NOT EXISTS Trip (TripId INTEGER PRIMARY KEY AUTOINCREMENT, TripNumber TEXT NOT NULL UNIQUE, DailyNumber INTEGER NOT NULL CHECK(DailyNumber > 0), OperationalDateKey TEXT NOT NULL, VehicleId INTEGER NOT NULL, DriverId INTEGER NOT NULL, VehicleNameSnapshot TEXT NOT NULL, DriverNameSnapshot TEXT NOT NULL, Status TEXT NOT NULL CHECK(Status IN ('ON_ROAD','RETURN_RECORDED_INTERNAL','CLOSED')), RequestKey TEXT NOT NULL UNIQUE, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ClosedAtUtc TEXT NULL, UNIQUE(OperationalDateKey,DailyNumber), FOREIGN KEY(VehicleId) REFERENCES Vehicle(VehicleId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(DriverId) REFERENCES Driver(DriverId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS TripItem (TripItemId INTEGER PRIMARY KEY AUTOINCREMENT, TripId INTEGER NOT NULL, ProductId INTEGER NOT NULL, ProductCodeSnapshot TEXT NOT NULL, ProductNameSnapshot TEXT NOT NULL, UnitSnapshot TEXT NOT NULL, AppliedSalePricePiasters INTEGER NOT NULL CHECK(AppliedSalePricePiasters >= 0), InitialIssuedQuantity INTEGER NOT NULL DEFAULT 0 CHECK(InitialIssuedQuantity >= 0), CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, UNIQUE(TripId,ProductId), FOREIGN KEY(TripId) REFERENCES Trip(TripId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS TripRestock (TripRestockId INTEGER PRIMARY KEY AUTOINCREMENT, TripId INTEGER NOT NULL, ProductId INTEGER NOT NULL, Quantity INTEGER NOT NULL CHECK(Quantity > 0), OperationalDateKey TEXT NOT NULL, RequestId TEXT NOT NULL, InventoryEventId INTEGER NOT NULL, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, UNIQUE(TripId,ProductId,RequestId), FOREIGN KEY(TripId) REFERENCES Trip(TripId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(InventoryEventId) REFERENCES InventoryEvent(InventoryEventId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS TripReturn (TripReturnId INTEGER PRIMARY KEY AUTOINCREMENT, TripId INTEGER NOT NULL UNIQUE, CashReturnedPiasters INTEGER NOT NULL CHECK(CashReturnedPiasters >= 0), ReviewReason TEXT NULL, OperationalDateKey TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, FOREIGN KEY(TripId) REFERENCES Trip(TripId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS TripReturnItem (TripReturnItemId INTEGER PRIMARY KEY AUTOINCREMENT, TripReturnId INTEGER NOT NULL, ProductId INTEGER NOT NULL, InventoryLotId INTEGER NOT NULL, ReturnedQuantity INTEGER NOT NULL CHECK(ReturnedQuantity > 0), CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, UNIQUE(TripReturnId,ProductId,InventoryLotId), FOREIGN KEY(TripReturnId) REFERENCES TripReturn(TripReturnId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(InventoryLotId) REFERENCES InventoryLot(InventoryLotId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS TripCashHandover (CashHandoverId INTEGER PRIMARY KEY AUTOINCREMENT, TripId INTEGER NOT NULL UNIQUE, TripReturnId INTEGER NOT NULL, ExpectedAmountPiasters INTEGER NOT NULL CHECK(ExpectedAmountPiasters >= 0), OperationalDateKey TEXT NOT NULL, ReferenceType TEXT NOT NULL, ReferenceId TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, FOREIGN KEY(TripId) REFERENCES Trip(TripId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(TripReturnId) REFERENCES TripReturn(TripReturnId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS TripLotAllocation (TripLotAllocationId INTEGER PRIMARY KEY AUTOINCREMENT, TripId INTEGER NOT NULL, ProductId INTEGER NOT NULL, InventoryLotId INTEGER NOT NULL, LocationId INTEGER NOT NULL, AllocatedQuantity INTEGER NOT NULL CHECK(AllocatedQuantity >= 0), RemainingQuantity INTEGER NOT NULL CHECK(RemainingQuantity >= 0), ReferenceType TEXT NOT NULL, ReferenceId TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, CHECK(RemainingQuantity <= AllocatedQuantity), UNIQUE(TripId,InventoryLotId,LocationId,ReferenceId), FOREIGN KEY(TripId) REFERENCES Trip(TripId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(InventoryLotId) REFERENCES InventoryLot(InventoryLotId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(LocationId) REFERENCES InventoryLocation(LocationId) ON UPDATE CASCADE ON DELETE RESTRICT);");

            Execute(connection, "CREATE TABLE IF NOT EXISTS InventoryLotBalance (InventoryLotId INTEGER NOT NULL, LocationId INTEGER NOT NULL, Quantity INTEGER NOT NULL CHECK(Quantity >= 0), UpdatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, PRIMARY KEY(InventoryLotId,LocationId), FOREIGN KEY(InventoryLotId) REFERENCES InventoryLot(InventoryLotId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(LocationId) REFERENCES InventoryLocation(LocationId) ON UPDATE CASCADE ON DELETE RESTRICT);");

            Execute(connection, "CREATE TABLE IF NOT EXISTS CustomerInvoice (CustomerInvoiceId INTEGER PRIMARY KEY AUTOINCREMENT, InvoiceNumber TEXT NOT NULL UNIQUE, CustomerId INTEGER NOT NULL, TripId INTEGER NULL, OperationalDateKey TEXT NOT NULL, Status TEXT NOT NULL CHECK(Status IN ('SAVED','POSTED')), GoodsSubtotalPiasters INTEGER NOT NULL CHECK(GoodsSubtotalPiasters >= 0), DiscountPiasters INTEGER NOT NULL DEFAULT 0 CHECK(DiscountPiasters >= 0), AppliedCustomerCreditPiasters INTEGER NOT NULL DEFAULT 0 CHECK(AppliedCustomerCreditPiasters >= 0), NetAmountDuePiasters INTEGER NOT NULL CHECK(NetAmountDuePiasters >= 0), CustomerCashPaidPiasters INTEGER NOT NULL DEFAULT 0 CHECK(CustomerCashPaidPiasters >= 0), InvoiceSettlementBalancePiasters INTEGER NOT NULL, PreviousSignedBalancePiasters INTEGER NOT NULL, FinalSignedBalancePiasters INTEGER NOT NULL, LedgerDeltaPiasters INTEGER NOT NULL, RequestKey TEXT NOT NULL UNIQUE, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, PostedAtUtc TEXT NULL, FOREIGN KEY(CustomerId) REFERENCES Customer(CustomerId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(TripId) REFERENCES Trip(TripId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS CustomerInvoiceItem (CustomerInvoiceItemId INTEGER PRIMARY KEY AUTOINCREMENT, CustomerInvoiceId INTEGER NOT NULL, ProductId INTEGER NOT NULL, ProductCodeSnapshot TEXT NOT NULL, ProductNameSnapshot TEXT NOT NULL, UnitSnapshot TEXT NOT NULL, Quantity INTEGER NOT NULL CHECK(Quantity > 0), UnitSalePricePiasters INTEGER NOT NULL CHECK(UnitSalePricePiasters >= 0), LineTotalPiasters INTEGER NOT NULL CHECK(LineTotalPiasters >= 0), FOREIGN KEY(CustomerInvoiceId) REFERENCES CustomerInvoice(CustomerInvoiceId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT);");

            Execute(connection, "CREATE TABLE IF NOT EXISTS CompanyPurchaseOrder (CompanyPurchaseOrderId INTEGER PRIMARY KEY AUTOINCREMENT, OrderNumber TEXT NOT NULL UNIQUE, SequenceNumber INTEGER NOT NULL UNIQUE, OperationalDateKey TEXT NOT NULL, Status TEXT NOT NULL CHECK(Status IN ('DRAFT','APPROVED')), TotalAmountPiasters INTEGER NOT NULL CHECK(TotalAmountPiasters >= 0), ReceiptPaymentPiasters INTEGER NOT NULL DEFAULT 0 CHECK(ReceiptPaymentPiasters >= 0), RemainingPiasters INTEGER NOT NULL CHECK(RemainingPiasters >= 0), RequestKey TEXT NOT NULL UNIQUE, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, ApprovedAtUtc TEXT NULL);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS CompanyPurchaseOrderItem (ItemId INTEGER PRIMARY KEY AUTOINCREMENT, CompanyPurchaseOrderId INTEGER NOT NULL, ProductId INTEGER NOT NULL, ProductCodeSnapshot TEXT NOT NULL, ProductNameSnapshot TEXT NOT NULL, Quantity INTEGER NOT NULL CHECK(Quantity > 0), PurchaseUnitPricePiasters INTEGER NOT NULL CHECK(PurchaseUnitPricePiasters >= 0), NewSalePricePiasters INTEGER NOT NULL CHECK(NewSalePricePiasters >= 0), LineTotalPiasters INTEGER NOT NULL CHECK(LineTotalPiasters >= 0), InventoryLotId INTEGER NULL, FOREIGN KEY(CompanyPurchaseOrderId) REFERENCES CompanyPurchaseOrder(CompanyPurchaseOrderId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(InventoryLotId) REFERENCES InventoryLot(InventoryLotId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS CompanyPayment (CompanyPaymentId INTEGER PRIMARY KEY AUTOINCREMENT, SequenceNumber INTEGER NOT NULL UNIQUE, OperationalDateKey TEXT NOT NULL, AmountPiasters INTEGER NOT NULL CHECK(AmountPiasters > 0), Note TEXT NULL, RequestKey TEXT NOT NULL UNIQUE, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS CompanyBonus (CompanyBonusId INTEGER PRIMARY KEY AUTOINCREMENT, SequenceNumber INTEGER NOT NULL UNIQUE, OperationalDateKey TEXT NOT NULL, BonusAmountPiasters INTEGER NOT NULL CHECK(BonusAmountPiasters > 0), BonusAppliedToDebtPiasters INTEGER NOT NULL CHECK(BonusAppliedToDebtPiasters >= 0), BonusAddedToProfitPiasters INTEGER NOT NULL CHECK(BonusAddedToProfitPiasters >= 0), RequestKey TEXT NOT NULL UNIQUE, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, CHECK(BonusAmountPiasters = BonusAppliedToDebtPiasters + BonusAddedToProfitPiasters));");

            Execute(connection, "CREATE TABLE IF NOT EXISTS CashDrawer (DrawerId INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0,1)));");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS UX_CashDrawer_Name ON CashDrawer(Name);");
            Execute(connection, "INSERT OR IGNORE INTO CashDrawer(Name,IsActive) VALUES ('الدرج الرئيسي',1);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS CashMovement (CashMovementId INTEGER PRIMARY KEY AUTOINCREMENT, DrawerId INTEGER NOT NULL, Direction TEXT NOT NULL CHECK(Direction IN ('IN','OUT')), AmountPiasters INTEGER NOT NULL CHECK(AmountPiasters > 0), MovementType TEXT NOT NULL CHECK(MovementType IN ('CUSTOMER_COLLECTION','TRIP_CASH_HANDOVER','PRIOR_DEBT_COLLECTION','COMPANY_RECEIPT_PAYMENT','COMPANY_PAYMENT','EXPENSE','EXPENSE_REPAYMENT')), OperationalDateKey TEXT NOT NULL, ReferenceType TEXT NOT NULL, ReferenceId TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, UNIQUE(ReferenceType,ReferenceId,MovementType), FOREIGN KEY(DrawerId) REFERENCES CashDrawer(DrawerId) ON UPDATE CASCADE ON DELETE RESTRICT);");

            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_InventoryEvent_OperationalDate ON InventoryEvent(OperationalDateKey);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_CustomerLedgerEntry_OperationalDate ON CustomerLedgerEntry(OperationalDateKey);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_Trip_OperationalDate ON Trip(OperationalDateKey);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_TripRestock_OperationalDate ON TripRestock(OperationalDateKey);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_TripReturn_OperationalDate ON TripReturn(OperationalDateKey);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_CustomerInvoice_OperationalDate ON CustomerInvoice(OperationalDateKey);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_CompanyPurchaseOrder_OperationalDate ON CompanyPurchaseOrder(OperationalDateKey);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_CompanyPayment_OperationalDate ON CompanyPayment(OperationalDateKey);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_CompanyBonus_OperationalDate ON CompanyBonus(OperationalDateKey);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_CashMovement_OperationalDate ON CashMovement(OperationalDateKey);");

            EnsurePhase2Triggers(connection);
        }

        public static void MigrateToVersion2(SQLiteConnection connection)
        {
            Execute(connection, "CREATE TABLE InventoryLocation (LocationId INTEGER PRIMARY KEY AUTOINCREMENT, Code TEXT NOT NULL COLLATE NOCASE, Name TEXT NOT NULL, LocationType TEXT NOT NULL CHECK(LocationType IN ('WAREHOUSE','VEHICLE')), VehicleReferenceId TEXT NULL, IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0,1)), UNIQUE(Code));");
            Execute(connection, "INSERT OR IGNORE INTO InventoryLocation(Code,Name,LocationType) VALUES ('MAIN-WAREHOUSE','المخزن الرئيسي','WAREHOUSE');");

            Execute(connection, "ALTER TABLE InventoryEvent ADD COLUMN MovementType TEXT NOT NULL DEFAULT 'ADJUSTMENT';");
            Execute(connection, "ALTER TABLE InventoryEvent ADD COLUMN SourceLocationId INTEGER NULL REFERENCES InventoryLocation(LocationId);");
            Execute(connection, "ALTER TABLE InventoryEvent ADD COLUMN DestinationLocationId INTEGER NULL REFERENCES InventoryLocation(LocationId);");
            Execute(connection, "ALTER TABLE InventoryEvent ADD COLUMN OperationalDateKey TEXT NULL;");
            Execute(connection, "ALTER TABLE InventoryEvent ADD COLUMN ReferenceType TEXT NOT NULL DEFAULT 'LEGACY';");
            Execute(connection, "ALTER TABLE InventoryEvent ADD COLUMN ReferenceId TEXT NOT NULL DEFAULT 'LEGACY';");
            Execute(connection, "ALTER TABLE InventoryEvent ADD COLUMN OriginalInventoryEventId INTEGER NULL REFERENCES InventoryEvent(InventoryEventId);");
            Execute(connection, "ALTER TABLE InventoryEvent ADD COLUMN IsReversal INTEGER NOT NULL DEFAULT 0 CHECK(IsReversal IN (0,1));");
            Execute(connection, "ALTER TABLE InventoryEvent ADD COLUMN CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP;");

            Execute(connection, "CREATE TABLE IF NOT EXISTS InventoryBalance (ProductId INTEGER NOT NULL, LocationId INTEGER NOT NULL, Quantity INTEGER NOT NULL DEFAULT 0 CHECK(Quantity >= 0), UpdatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, PRIMARY KEY(ProductId,LocationId), FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(LocationId) REFERENCES InventoryLocation(LocationId) ON UPDATE CASCADE ON DELETE RESTRICT);");

            Execute(connection, "CREATE TABLE IF NOT EXISTS InventoryLot (InventoryLotId INTEGER PRIMARY KEY AUTOINCREMENT, ProductId INTEGER NOT NULL, SourceReferenceType TEXT NOT NULL, SourceReferenceId TEXT NOT NULL, SequenceNumber INTEGER NOT NULL UNIQUE, QuantityOriginal INTEGER NOT NULL CHECK(QuantityOriginal >= 0), QuantityRemaining INTEGER NOT NULL CHECK(QuantityRemaining >= 0), UnitCostPiasters INTEGER NOT NULL CHECK(UnitCostPiasters >= 0), ReceivedAtOperationalDate TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, CHECK(QuantityRemaining <= QuantityOriginal), FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS InventoryLotConsumption (ConsumptionId INTEGER PRIMARY KEY AUTOINCREMENT, InventoryLotId INTEGER NOT NULL, InventoryEventId INTEGER NOT NULL, Quantity INTEGER NOT NULL CHECK(Quantity > 0), UnitCostPiasters INTEGER NOT NULL CHECK(UnitCostPiasters >= 0), CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, UNIQUE(InventoryLotId,InventoryEventId), FOREIGN KEY(InventoryLotId) REFERENCES InventoryLot(InventoryLotId), FOREIGN KEY(InventoryEventId) REFERENCES InventoryEvent(InventoryEventId));");

            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_InventoryEvent_ProductLocation ON InventoryEvent(ProductId,DestinationLocationId,SourceLocationId);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_InventoryEvent_Sequence ON InventoryEvent(SequenceNumber);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_InventoryLot_FIFO ON InventoryLot(ProductId,SequenceNumber,InventoryLotId);");

            Execute(connection, "ALTER TABLE CustomerLedgerEntry ADD COLUMN MovementType TEXT NOT NULL DEFAULT 'LEGACY';");
            Execute(connection, "ALTER TABLE CustomerLedgerEntry ADD COLUMN SignedAmountPiasters INTEGER NOT NULL DEFAULT 0;");
            Execute(connection, "ALTER TABLE CustomerLedgerEntry ADD COLUMN OperationalDateKey TEXT NULL;");
            Execute(connection, "ALTER TABLE CustomerLedgerEntry ADD COLUMN OriginalLedgerEntryId INTEGER NULL REFERENCES CustomerLedgerEntry(LedgerEntryId);");
            Execute(connection, "ALTER TABLE CustomerLedgerEntry ADD COLUMN IsReversal INTEGER NOT NULL DEFAULT 0 CHECK(IsReversal IN (0,1));");

            Execute(connection, "UPDATE CustomerLedgerEntry SET MovementType=CASE WHEN EntryType='DEBIT' THEN 'SALE' ELSE 'PAYMENT' END, SignedAmountPiasters=CASE WHEN EntryType='DEBIT' THEN AmountPiasters ELSE -AmountPiasters END;");
            Execute(connection, "DROP INDEX IF EXISTS UX_CustomerLedgerEntry_Reference;");
            Execute(connection, "CREATE UNIQUE INDEX UX_CustomerLedgerReference_Movement ON CustomerLedgerEntry(ReferenceType,ReferenceId,MovementType);");

            Execute(connection, "ALTER TABLE RequestDeduplication ADD COLUMN PayloadHash TEXT NOT NULL DEFAULT '';");
            Execute(connection, "ALTER TABLE RequestDeduplication ADD COLUMN Status TEXT NOT NULL DEFAULT 'COMPLETED';");
            Execute(connection, "ALTER TABLE RequestDeduplication ADD COLUMN ResultReferenceType TEXT NULL;");
            Execute(connection, "ALTER TABLE RequestDeduplication ADD COLUMN ResultReferenceId TEXT NULL;");
            Execute(connection, "ALTER TABLE RequestDeduplication ADD COLUMN UpdatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP;");

            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_RequestDeduplication_Operation_Fingerprint ON RequestDeduplication(RequestType,PayloadHash);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_CustomerLedgerEntry_CustomerSequence ON CustomerLedgerEntry(CustomerId,LedgerEntryId);");
            EnsurePhase2Triggers(connection);
        }

        public static void EnsurePhase2Triggers(SQLiteConnection connection)
        {
            Execute(connection, "DROP TRIGGER IF EXISTS TR_CustomerLedger_SignedAmount_Insert;");
            Execute(connection, "DROP TRIGGER IF EXISTS TR_CustomerLedger_SignedAmount_Update;");
            Execute(connection, "CREATE TRIGGER TR_CustomerLedger_SignedAmount_Insert BEFORE INSERT ON CustomerLedgerEntry WHEN (NEW.SignedAmountPiasters > 0 AND (NEW.EntryType != 'DEBIT' OR NEW.AmountPiasters != NEW.SignedAmountPiasters)) OR (NEW.SignedAmountPiasters < 0 AND (NEW.EntryType != 'CREDIT' OR NEW.AmountPiasters != -NEW.SignedAmountPiasters)) OR NEW.SignedAmountPiasters = 0 BEGIN SELECT RAISE(ABORT, 'Invalid signed customer ledger amount'); END;");
            Execute(connection, "CREATE TRIGGER TR_CustomerLedger_SignedAmount_Update BEFORE UPDATE OF SignedAmountPiasters,AmountPiasters,EntryType ON CustomerLedgerEntry BEGIN SELECT CASE WHEN (NEW.SignedAmountPiasters > 0 AND (NEW.EntryType != 'DEBIT' OR NEW.AmountPiasters != NEW.SignedAmountPiasters)) OR (NEW.SignedAmountPiasters < 0 AND (NEW.EntryType != 'CREDIT' OR NEW.AmountPiasters != -NEW.SignedAmountPiasters)) OR NEW.SignedAmountPiasters = 0 THEN RAISE(ABORT,'Invalid signed customer ledger amount') END; END;");
            Execute(connection, "CREATE TRIGGER IF NOT EXISTS TR_InventoryEvent_InvalidTransfer BEFORE INSERT ON InventoryEvent WHEN NEW.MovementType NOT IN ('OPENING','RECEIPT','TRANSFER','LOAD','SALE','CUSTOMER_RETURN','VEHICLE_RETURN','DAMAGE','LOSS','GAIN','ADJUSTMENT','REVERSAL') BEGIN SELECT RAISE(ABORT,'Invalid inventory movement type'); END;");
        }

        public static void MigrateToVersion4(SQLiteConnection connection)
        {
            Execute(connection, "CREATE TABLE IF NOT EXISTS ExpensePerson (PersonId INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, NameKey TEXT NOT NULL COLLATE NOCASE UNIQUE, IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0,1)), CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, CreatedOperationalDateKey TEXT NOT NULL);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS ExpenseTransaction (ExpenseTransactionId INTEGER PRIMARY KEY AUTOINCREMENT, PersonId INTEGER NOT NULL, Direction TEXT NOT NULL CHECK(Direction IN ('TAKEN','REPAID')), AmountPiasters INTEGER NOT NULL CHECK(AmountPiasters > 0), Note TEXT NULL CHECK(Note IS NULL OR length(Note) <= 240), OperationalDateKey TEXT NOT NULL, SequenceNumber INTEGER NOT NULL UNIQUE, RequestKey TEXT NOT NULL COLLATE NOCASE UNIQUE, RequestFingerprint TEXT NOT NULL, CashMovementId INTEGER NOT NULL UNIQUE, ReversalOfExpenseTransactionId INTEGER NULL REFERENCES ExpenseTransaction(ExpenseTransactionId) ON UPDATE CASCADE ON DELETE RESTRICT, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, FOREIGN KEY(PersonId) REFERENCES ExpensePerson(PersonId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(CashMovementId) REFERENCES CashMovement(CashMovementId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS UX_ExpenseTransaction_Reversal ON ExpenseTransaction(ReversalOfExpenseTransactionId) WHERE ReversalOfExpenseTransactionId IS NOT NULL;");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_ExpenseTransaction_PersonDateSequence ON ExpenseTransaction(PersonId,OperationalDateKey,SequenceNumber);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_ExpenseTransaction_Date ON ExpenseTransaction(OperationalDateKey);");

            Execute(connection, "CREATE TABLE IF NOT EXISTS ExpenseCategory (ExpenseCategoryId INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, NameKey TEXT NOT NULL COLLATE NOCASE UNIQUE, IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0,1)), CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, CreatedOperationalDateKey TEXT NOT NULL);");
            Execute(connection, "CREATE TABLE IF NOT EXISTS Expense (ExpenseId INTEGER PRIMARY KEY AUTOINCREMENT, ExpenseCategoryId INTEGER NOT NULL, AmountPiasters INTEGER NOT NULL CHECK(AmountPiasters > 0), Note TEXT NULL CHECK(Note IS NULL OR length(Note) <= 240), OperationalDateKey TEXT NOT NULL, SequenceNumber INTEGER NOT NULL UNIQUE, RequestKey TEXT NOT NULL COLLATE NOCASE UNIQUE, RequestFingerprint TEXT NOT NULL, CashMovementId INTEGER NOT NULL UNIQUE, ReversalOfExpenseId INTEGER NULL REFERENCES Expense(ExpenseId) ON UPDATE CASCADE ON DELETE RESTRICT, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP, FOREIGN KEY(ExpenseCategoryId) REFERENCES ExpenseCategory(ExpenseCategoryId) ON UPDATE CASCADE ON DELETE RESTRICT, FOREIGN KEY(CashMovementId) REFERENCES CashMovement(CashMovementId) ON UPDATE CASCADE ON DELETE RESTRICT);");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS UX_Expense_Reversal ON Expense(ReversalOfExpenseId) WHERE ReversalOfExpenseId IS NOT NULL;");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_Expense_CategoryDateSequence ON Expense(ExpenseCategoryId,OperationalDateKey,SequenceNumber);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_Expense_Date ON Expense(OperationalDateKey);");
            Execute(connection, "CREATE UNIQUE INDEX IF NOT EXISTS UX_CashDrawer_OneActive ON CashDrawer(IsActive) WHERE IsActive=1;");
            Execute(connection, "CREATE TRIGGER IF NOT EXISTS TR_CashDrawer_Singleton_Insert BEFORE INSERT ON CashDrawer WHEN EXISTS(SELECT 1 FROM CashDrawer) BEGIN SELECT RAISE(ABORT,'Only one cash drawer is supported'); END;");
            Execute(connection, "CREATE TRIGGER IF NOT EXISTS TR_Expense_Immutable_Update BEFORE UPDATE ON Expense BEGIN SELECT RAISE(ABORT,'Expense records are immutable'); END;");
            Execute(connection, "CREATE TRIGGER IF NOT EXISTS TR_Expense_Immutable_Delete BEFORE DELETE ON Expense BEGIN SELECT RAISE(ABORT,'Expense records are immutable'); END;");
            Execute(connection, "CREATE TRIGGER IF NOT EXISTS TR_ExpenseTransaction_Immutable_Update BEFORE UPDATE ON ExpenseTransaction BEGIN SELECT RAISE(ABORT,'Expense transaction records are immutable'); END;");
            Execute(connection, "CREATE TRIGGER IF NOT EXISTS TR_ExpenseTransaction_Immutable_Delete BEFORE DELETE ON ExpenseTransaction BEGIN SELECT RAISE(ABORT,'Expense transaction records are immutable'); END;");
        }

        public static void MigrateToVersion5(SQLiteConnection connection)
        {
            Execute(connection, "CREATE TABLE IF NOT EXISTS Pledge (PledgeId INTEGER PRIMARY KEY AUTOINCREMENT, PersonName TEXT NOT NULL CHECK(length(PersonName) BETWEEN 1 AND 120), BoxCount INTEGER NOT NULL CHECK(typeof(BoxCount)='integer' AND BoxCount > 0), DepositPiasters INTEGER NOT NULL CHECK(typeof(DepositPiasters)='integer' AND DepositPiasters > 0), OperationalDateKey TEXT NOT NULL, RequestKey TEXT NOT NULL COLLATE NOCASE UNIQUE, CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_Pledge_OperationalDateKey ON Pledge(OperationalDateKey);");
            Execute(connection, "CREATE INDEX IF NOT EXISTS IX_Pledge_PersonName ON Pledge(PersonName);");
        }

        public static void MigrateToVersion6(SQLiteConnection connection)
        {
            EnsureColumn(connection, "Product", "LowStockThresholdMilli",
                "INTEGER NOT NULL DEFAULT 0 CHECK(typeof(LowStockThresholdMilli)='integer' AND LowStockThresholdMilli >= 0)");
        }

        private static void Execute(SQLiteConnection connection, string sql)
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }
    }
}
