using System;
using System.IO;
using System.Net;
using System.Text;
using Omar.Backend.Data;
using Omar.Backend.Services;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data.SQLite;

namespace Omar.Backend.Http
{
    internal sealed class LocalHttpServer : IDisposable
    {
        private readonly HttpListener _listener = new HttpListener();
        private readonly SqliteDatabase _database;
        private readonly ServerSettings _settings;
        private readonly HttpRouter _router = new HttpRouter();
        private readonly StaticFileService _staticFiles;
        private readonly ProductInventoryService _products = new ProductInventoryService();
        private readonly FleetTripService _fleet = new FleetTripService();
        private readonly CustomerTripService _customers = new CustomerTripService();
        private readonly CompanyAccountService _company = new CompanyAccountService();
        private readonly PledgeService _pledges = new PledgeService();
        private readonly ExpenseService _expenses = new ExpenseService();
        private readonly ReportService _reports = new ReportService();
        private volatile bool _running;

        public LocalHttpServer(ServerSettings settings, SqliteDatabase database)
        {
            _settings = settings;
            _database = database;
            _staticFiles = new StaticFileService(settings.FrontendPath);
            _listener.Prefixes.Add(settings.Prefix);
        }

        public void Start()
        {
            _listener.Start();
            _running = true;
        }

        public void Run()
        {
            while (_running)
            {
                try
                {
                    var context = _listener.GetContext();
                    Handle(context);
                }
                catch (Exception exception)
                {
                    if (!_running) return;
                    RuntimeLog.Error("HTTP request loop", exception);
                }
            }
        }

        private void Handle(HttpListenerContext context)
        {
            try
            {
                var route = _router.Route(context.Request.HttpMethod, context.Request.Url.AbsolutePath);
                if (route.Kind == HttpRouteKind.MethodNotAllowed)
                {
                    Write(context, HttpStatusCode.MethodNotAllowed, "method_not_allowed", "The requested method is not supported for this endpoint.");
                    return;
                }

                if (route.Kind == HttpRouteKind.NotFound)
                {
                    if (IsApiPath(context.Request.Url.AbsolutePath))
                        Write(context, HttpStatusCode.NotFound, "not_found", "The requested path does not exist.");
                    else
                        _staticFiles.Serve(context);
                    return;
                }

                if (route.Kind != HttpRouteKind.Health)
                {
                    if (IsCompanyRoute(route.Kind))
                    {
                        HandleCompany(context, route);
                        return;
                    }
                    if (IsPledgeRoute(route.Kind))
                    {
                        HandlePledges(context, route);
                        return;
                    }
                    if (IsExpensesAndReportsRoute(route.Kind))
                    {
                        HandleExpensesAndReports(context, route);
                        return;
                    }
                    if (IsCustomerRoute(route.Kind))
                    {
                        HandleCustomers(context, route);
                        return;
                    }
                    if (IsFleetRoute(route.Kind))
                    {
                        HandleFleet(context, route);
                        return;
                    }
                    HandleProducts(context, route);
                    return;
                }

                bool databaseConnected = _database.TestConnection();
                var status = databaseConnected ? "ok" : "degraded";
                var database = databaseConnected ? "connected" : "disconnected";
                var body = JsonResponse.Health(status, database, _settings.ApplicationVersion, "NET Framework 4.8; x86");
                WriteResponse(context, databaseConnected ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable, "application/json; charset=utf-8", body);
            }
            catch (Exception exception)
            {
                RuntimeLog.Error("HTTP request handling", exception);
                Write(context, HttpStatusCode.InternalServerError, "internal_error", "An internal server error occurred.");
            }
        }

        private static bool IsApiPath(string path)
        {
            return string.Equals(path, "/api", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsPledgeRoute(HttpRouteKind kind)
        {
            return kind == HttpRouteKind.PledgeList ||
                kind == HttpRouteKind.PledgeCreate ||
                kind == HttpRouteKind.PledgeSettle;
        }

        private void HandlePledges(HttpListenerContext context, HttpRouteResult route)
        {
            try
            {
                using (var connection = _database.OpenConnection())
                {
                    if (route.Kind == HttpRouteKind.PledgeSettle)
                    {
                        _pledges.Settle(connection, route.Id);
                        WriteResponse(context, HttpStatusCode.NoContent, "application/json; charset=utf-8", string.Empty);
                        return;
                    }

                    object result;
                    if (route.Kind == HttpRouteKind.PledgeList)
                    {
                        result = _pledges.List(connection);
                    }
                    else if (route.Kind == HttpRouteKind.PledgeCreate)
                    {
                        var input = ReadJson(context);
                        result = _pledges.Create(connection, input, GetRequestKey(context, input));
                    }
                    else
                    {
                        throw new InvalidOperationException("Unsupported pledge route.");
                    }

                    WriteResponse(context, HttpStatusCode.OK, "application/json; charset=utf-8", JsonResponse.Serialize(result));
                }
            }
            catch (ApiException exception)
            {
                Write(context, (HttpStatusCode)exception.StatusCode, exception.ErrorCode, exception.Message);
            }
            catch (OverflowException)
            {
                Write(context, HttpStatusCode.Conflict, "amount_overflow", "تجاوز مجموع الرهون الحد العددي المسموح.");
            }
            catch (SQLiteException exception)
            {
                RuntimeLog.Error("Pledge HTTP request", exception);
                Write(context, HttpStatusCode.BadRequest, "validation_error", "بيانات الرهن غير صالحة.");
            }
            catch (Exception exception)
            {
                RuntimeLog.Error("Pledge HTTP request", exception);
                Write(context, HttpStatusCode.InternalServerError, "internal_error", "An internal server error occurred.");
            }
        }

        private static bool IsExpensesAndReportsRoute(HttpRouteKind kind)
        {
            return kind == HttpRouteKind.ExpensePersonList || kind == HttpRouteKind.ExpensePersonGet ||
                kind == HttpRouteKind.ExpensePersonCreate || kind == HttpRouteKind.ExpensePersonStatement ||
                kind == HttpRouteKind.ExpenseTransactionList || kind == HttpRouteKind.ExpenseTransactionCreate ||
                kind == HttpRouteKind.ExpenseTransactionReverse || kind == HttpRouteKind.ExpenseCategoryList ||
                kind == HttpRouteKind.ExpenseCategoryCreate || kind == HttpRouteKind.ExpenseCategoryDeactivate ||
                kind == HttpRouteKind.ExpenseList || kind == HttpRouteKind.ExpenseCreate ||
                kind == HttpRouteKind.ExpenseReverse || kind == HttpRouteKind.ReportSummary ||
                kind == HttpRouteKind.ReportDaily;
        }

        private void HandleExpensesAndReports(HttpListenerContext context, HttpRouteResult route)
        {
            try
            {
                using (var connection = _database.OpenConnection())
                {
                    object result;
                    switch (route.Kind)
                    {
                        case HttpRouteKind.ExpensePersonList:
                            result = _expenses.ListPeople(connection);
                            break;
                        case HttpRouteKind.ExpensePersonGet:
                            result = _expenses.GetPerson(connection, route.Id);
                            break;
                        case HttpRouteKind.ExpensePersonCreate:
                            var person = ReadJson(context);
                            result = _expenses.CreatePerson(connection, person, GetRequestKey(context, person));
                            break;
                        case HttpRouteKind.ExpensePersonStatement:
                            result = _expenses.GetStatement(connection, route.Id);
                            break;
                        case HttpRouteKind.ExpenseTransactionList:
                            var transactionQuery = ParseQuery(context.Request.Url.Query);
                            result = _expenses.ListTransactions(connection, transactionQuery["from"], transactionQuery["to"]);
                            break;
                        case HttpRouteKind.ExpenseTransactionCreate:
                            var expenseTransaction = ReadJson(context);
                            result = _expenses.CreateTransaction(connection, expenseTransaction, GetRequestKey(context, expenseTransaction));
                            break;
                        case HttpRouteKind.ExpenseTransactionReverse:
                            var reverseTransaction = ReadJson(context);
                            result = _expenses.ReverseTransaction(connection, route.Id, reverseTransaction, GetRequestKey(context, reverseTransaction));
                            break;
                        case HttpRouteKind.ExpenseCategoryList:
                            result = _expenses.ListCategories(connection);
                            break;
                        case HttpRouteKind.ExpenseCategoryCreate:
                            var category = ReadJson(context);
                            result = _expenses.CreateCategory(connection, category, GetRequestKey(context, category));
                            break;
                        case HttpRouteKind.ExpenseCategoryDeactivate:
                            var deactivate = ReadJson(context);
                            result = _expenses.DeactivateCategory(connection, route.Id, GetRequestKey(context, deactivate));
                            break;
                        case HttpRouteKind.ExpenseList:
                            var expenseQuery = ParseQuery(context.Request.Url.Query);
                            result = _expenses.ListExpenses(connection, expenseQuery["from"], expenseQuery["to"]);
                            break;
                        case HttpRouteKind.ExpenseCreate:
                            var expense = ReadJson(context);
                            result = _expenses.CreateExpense(connection, expense, GetRequestKey(context, expense));
                            break;
                        case HttpRouteKind.ExpenseReverse:
                            var reverseExpense = ReadJson(context);
                            result = _expenses.ReverseExpense(connection, route.Id, reverseExpense, GetRequestKey(context, reverseExpense));
                            break;
                        case HttpRouteKind.ReportSummary:
                            var reportQuery = ParseQuery(context.Request.Url.Query);
                            result = _reports.GetSummary(connection, reportQuery["period"], reportQuery["date"], reportQuery["year"], reportQuery["month"]);
                            break;
                        case HttpRouteKind.ReportDaily:
                            var dailyQuery = ParseQuery(context.Request.Url.Query);
                            result = _reports.GetSummary(connection, "daily", dailyQuery["date"], null, null);
                            break;
                        default:
                            throw new InvalidOperationException("Unsupported expense/report route.");
                    }
                    WriteResponse(context, HttpStatusCode.OK, "application/json; charset=utf-8", JsonResponse.Serialize(result));
                }
            }
            catch (ApiException exception)
            {
                Write(context, (HttpStatusCode)exception.StatusCode, exception.ErrorCode, exception.Message);
            }
            catch (OverflowException)
            {
                Write(context, HttpStatusCode.Conflict, "amount_overflow", "تجاوز المبلغ أو الرصيد الحد العددي المسموح.");
            }
            catch (SQLiteException exception)
            {
                RuntimeLog.Error("Expense/report HTTP request", exception);
                Write(context, HttpStatusCode.BadRequest, "validation_error", "بيانات العملية غير صالحة.");
            }
            catch (Exception exception)
            {
                RuntimeLog.Error("Expense/report HTTP request", exception);
                Write(context, HttpStatusCode.InternalServerError, "internal_error", "An internal server error occurred.");
            }
        }

        private static bool IsCompanyRoute(HttpRouteKind kind)
        {
            return kind == HttpRouteKind.CompanySummary ||
                kind == HttpRouteKind.CompanyPurchaseOrderList || kind == HttpRouteKind.CompanyPurchaseOrderGet ||
                kind == HttpRouteKind.CompanyPurchaseOrderCreate || kind == HttpRouteKind.CompanyBonusList ||
                kind == HttpRouteKind.CompanyBonusCreate || kind == HttpRouteKind.CompanyPaymentList ||
                kind == HttpRouteKind.CompanyPaymentCreate;
        }

        private void HandleCompany(HttpListenerContext context, HttpRouteResult route)
        {
            try
            {
                using (var connection = _database.OpenConnection())
                {
                    object result;
                    switch (route.Kind)
                    {
                        case HttpRouteKind.CompanySummary:
                            result = _company.Summary(connection);
                            break;
                        case HttpRouteKind.CompanyPurchaseOrderList:
                            result = _company.ListPurchaseOrders(connection);
                            break;
                        case HttpRouteKind.CompanyPurchaseOrderGet:
                            result = _company.GetPurchaseOrder(connection, route.Id);
                            break;
                        case HttpRouteKind.CompanyPurchaseOrderCreate:
                            var order = ReadJson(context);
                            result = _company.CreatePurchaseOrder(connection, order, GetRequestKey(context, order));
                            break;
                        case HttpRouteKind.CompanyBonusList:
                            result = _company.ListBonuses(connection);
                            break;
                        case HttpRouteKind.CompanyBonusCreate:
                            var bonus = ReadJson(context);
                            result = _company.CreateBonus(connection, bonus, GetRequestKey(context, bonus));
                            break;
                        case HttpRouteKind.CompanyPaymentList:
                            result = _company.ListPayments(connection);
                            break;
                        case HttpRouteKind.CompanyPaymentCreate:
                            var payment = ReadJson(context);
                            result = _company.CreatePayment(connection, payment, GetRequestKey(context, payment));
                            break;
                        default:
                            throw new InvalidOperationException("Unsupported company-account route.");
                    }
                    WriteResponse(context, HttpStatusCode.OK, "application/json; charset=utf-8", JsonResponse.Serialize(result));
                }
            }
            catch (ApiException exception)
            {
                Write(context, (HttpStatusCode)exception.StatusCode, exception.ErrorCode, exception.Message);
            }
            catch (SQLiteException exception)
            {
                RuntimeLog.Error("Company-account HTTP request", exception);
                Write(context, HttpStatusCode.BadRequest, "validation_error", "بيانات العملية غير صالحة.");
            }
            catch (Exception exception)
            {
                RuntimeLog.Error("Company-account HTTP request", exception);
                Write(context, HttpStatusCode.InternalServerError, "internal_error", "An internal server error occurred.");
            }
        }

        private static bool IsCustomerRoute(HttpRouteKind kind)
        {
            return kind == HttpRouteKind.CustomerList || kind == HttpRouteKind.CustomerGet ||
                kind == HttpRouteKind.CustomerCreate || kind == HttpRouteKind.CustomerUpdate ||
                kind == HttpRouteKind.CustomerActive || kind == HttpRouteKind.TripInvoiceSave ||
                kind == HttpRouteKind.TripClose;
        }

        private void HandleCustomers(HttpListenerContext context, HttpRouteResult route)
        {
            try
            {
                using (var connection = _database.OpenConnection())
                {
                    object result = null;
                    switch (route.Kind)
                    {
                        case HttpRouteKind.CustomerList:
                            var query = ParseQuery(context.Request.Url.Query);
                            bool? active = null;
                            if (!string.IsNullOrEmpty(query["active"])) { bool value; if (!bool.TryParse(query["active"], out value)) throw new ApiException("validation_error", 400, "فلتر حالة العميل غير صالح."); active = value; }
                            result = _customers.ListCustomers(connection, active);
                            break;
                        case HttpRouteKind.CustomerGet:
                            result = _customers.GetCustomer(connection, route.Id);
                            break;
                        case HttpRouteKind.CustomerCreate:
                            var create = ReadJson(context);
                            result = _customers.CreateCustomer(connection, create, GetRequestKey(context, create));
                            break;
                        case HttpRouteKind.CustomerUpdate:
                            var update = ReadJson(context);
                            result = _customers.UpdateCustomer(connection, route.Id, update, GetRequestKey(context, update));
                            break;
                        case HttpRouteKind.CustomerActive:
                            var activeInput = ReadJson(context);
                            bool isActive;
                            object activeValue;
                            if (!activeInput.TryGetValue("isActive", out activeValue) && !activeInput.TryGetValue("active", out activeValue))
                                throw new ApiException("validation_error", 400, "حالة العميل مطلوبة.");
                            if (!bool.TryParse(Convert.ToString(activeValue), out isActive)) throw new ApiException("validation_error", 400, "حالة العميل غير صالحة.");
                            result = _customers.SetCustomerActive(connection, route.Id, isActive, GetRequestKey(context, activeInput));
                            break;
                        case HttpRouteKind.TripInvoiceSave:
                            var invoice = ReadJson(context);
                            result = _customers.SaveInvoice(connection, route.Id, invoice, GetRequestKey(context, invoice));
                            break;
                        case HttpRouteKind.TripClose:
                            var close = ReadJson(context);
                            result = _customers.CloseTrip(connection, route.Id, close, GetRequestKey(context, close));
                            break;
                    }
                    WriteResponse(context, HttpStatusCode.OK, "application/json; charset=utf-8", JsonResponse.Serialize(result));
                }
            }
            catch (ApiException exception)
            {
                Write(context, (HttpStatusCode)exception.StatusCode, exception.ErrorCode, exception.Message);
            }
            catch (SQLiteException exception)
            {
                RuntimeLog.Error("Customer/trip-close HTTP request", exception);
                Write(context, HttpStatusCode.BadRequest, "validation_error", "بيانات العملية غير صالحة.");
            }
            catch (Exception exception)
            {
                RuntimeLog.Error("Customer/trip-close HTTP request", exception);
                Write(context, HttpStatusCode.InternalServerError, "internal_error", "An internal server error occurred.");
            }
        }

        private static bool IsFleetRoute(HttpRouteKind kind)
        {
            return kind == HttpRouteKind.VehicleList || kind == HttpRouteKind.VehicleGet ||
                kind == HttpRouteKind.VehicleCreate || kind == HttpRouteKind.VehicleUpdate || kind == HttpRouteKind.VehicleActive ||
                kind == HttpRouteKind.DriverList || kind == HttpRouteKind.DriverGet ||
                kind == HttpRouteKind.DriverCreate || kind == HttpRouteKind.DriverUpdate || kind == HttpRouteKind.DriverActive ||
                kind == HttpRouteKind.TripList || kind == HttpRouteKind.TripGet ||
                kind == HttpRouteKind.TripCreate || kind == HttpRouteKind.TripRestock || kind == HttpRouteKind.TripReturn;
        }

        private void HandleFleet(HttpListenerContext context, HttpRouteResult route)
        {
            try
            {
                using (var connection = _database.OpenConnection())
                {
                    object result = null;
                    switch (route.Kind)
                    {
                        case HttpRouteKind.VehicleList:
                            var vehicleQuery = ParseQuery(context.Request.Url.Query);
                            bool? vehicleActive = null;
                            if (!string.IsNullOrEmpty(vehicleQuery["active"]))
                            {
                                bool value;
                                if (!bool.TryParse(vehicleQuery["active"], out value))
                                    throw new ApiException("validation_error", 400, "فلتر حالة العربية غير صالح.");
                                vehicleActive = value;
                            }
                            result = _fleet.ListVehicles(connection, vehicleActive);
                            break;
                        case HttpRouteKind.VehicleGet:
                            result = _fleet.GetVehicle(connection, route.Id);
                            break;
                        case HttpRouteKind.VehicleCreate:
                            var vehicleCreate = ReadJson(context);
                            result = _fleet.CreateVehicle(connection, vehicleCreate, GetRequestKey(context, vehicleCreate));
                            break;
                        case HttpRouteKind.VehicleUpdate:
                            var vehicleUpdate = ReadJson(context);
                            result = _fleet.UpdateVehicle(connection, route.Id, vehicleUpdate, GetRequestKey(context, vehicleUpdate));
                            break;
                        case HttpRouteKind.VehicleActive:
                            var vehicleActiveInput = ReadJson(context);
                            bool vehicleIsActive;
                            object vehicleActiveValue;
                            if (!vehicleActiveInput.TryGetValue("isActive", out vehicleActiveValue) &&
                                !vehicleActiveInput.TryGetValue("active", out vehicleActiveValue))
                                throw new ApiException("validation_error", 400, "حالة العربية مطلوبة.");
                            if (!bool.TryParse(Convert.ToString(vehicleActiveValue), out vehicleIsActive))
                                throw new ApiException("validation_error", 400, "حالة العربية غير صالحة.");
                            result = _fleet.SetVehicleActive(connection, route.Id, vehicleIsActive, GetRequestKey(context, vehicleActiveInput));
                            break;
                        case HttpRouteKind.DriverList:
                            var driverQuery = ParseQuery(context.Request.Url.Query);
                            bool? driverActive = null;
                            if (!string.IsNullOrEmpty(driverQuery["active"]))
                            {
                                bool value;
                                if (!bool.TryParse(driverQuery["active"], out value))
                                    throw new ApiException("validation_error", 400, "فلتر حالة السائق غير صالح.");
                                driverActive = value;
                            }
                            result = _fleet.ListDrivers(connection, driverActive);
                            break;
                        case HttpRouteKind.DriverGet:
                            result = _fleet.GetDriver(connection, route.Id);
                            break;
                        case HttpRouteKind.DriverCreate:
                            var driverCreate = ReadJson(context);
                            result = _fleet.CreateDriver(connection, driverCreate, GetRequestKey(context, driverCreate));
                            break;
                        case HttpRouteKind.DriverUpdate:
                            var driverUpdate = ReadJson(context);
                            result = _fleet.UpdateDriver(connection, route.Id, driverUpdate, GetRequestKey(context, driverUpdate));
                            break;
                        case HttpRouteKind.DriverActive:
                            var driverActiveInput = ReadJson(context);
                            bool driverIsActive;
                            object driverActiveValue;
                            if (!driverActiveInput.TryGetValue("isActive", out driverActiveValue) &&
                                !driverActiveInput.TryGetValue("active", out driverActiveValue))
                                throw new ApiException("validation_error", 400, "حالة السائق مطلوبة.");
                            if (!bool.TryParse(Convert.ToString(driverActiveValue), out driverIsActive))
                                throw new ApiException("validation_error", 400, "حالة السائق غير صالحة.");
                            result = _fleet.SetDriverActive(connection, route.Id, driverIsActive, GetRequestKey(context, driverActiveInput));
                            break;
                        case HttpRouteKind.TripList:
                            result = _fleet.ListTrips(connection);
                            break;
                        case HttpRouteKind.TripGet:
                            result = _fleet.GetTrip(connection, route.Id);
                            break;
                        case HttpRouteKind.TripCreate:
                            var tripCreate = ReadJson(context);
                            result = _fleet.CreateTrip(connection, tripCreate, GetRequestKey(context, tripCreate));
                            break;
                        case HttpRouteKind.TripRestock:
                            var restock = ReadJson(context);
                            result = _fleet.RestockTrip(connection, route.Id, restock, GetRequestKey(context, restock));
                            break;
                        case HttpRouteKind.TripReturn:
                            var tripReturn = ReadJson(context);
                            result = _fleet.RecordReturn(connection, route.Id, tripReturn, GetRequestKey(context, tripReturn));
                            break;
                    }
                    WriteResponse(context, HttpStatusCode.OK, "application/json; charset=utf-8", JsonResponse.Serialize(result));
                }
            }
            catch (ApiException exception)
            {
                Write(context, (HttpStatusCode)exception.StatusCode, exception.ErrorCode, exception.Message);
            }
            catch (SQLiteException exception)
            {
                RuntimeLog.Error("Fleet/trip HTTP request", exception);
                Write(context, HttpStatusCode.BadRequest, "validation_error", "بيانات العملية غير صالحة.");
            }
            catch (Exception exception)
            {
                RuntimeLog.Error("Fleet/trip HTTP request", exception);
                Write(context, HttpStatusCode.InternalServerError, "internal_error", "An internal server error occurred.");
            }
        }

        private void HandleProducts(HttpListenerContext context, HttpRouteResult route)
        {
            try
            {
                using (var connection = _database.OpenConnection())
                {
                    object result = null;
                    switch (route.Kind)
                    {
                        case HttpRouteKind.ProductList:
                            var query = ParseQuery(context.Request.Url.Query);
                            bool? active = null;
                            if (!string.IsNullOrWhiteSpace(query["active"]))
                            {
                                bool parsed;
                                if (!bool.TryParse(query["active"], out parsed))
                                    throw new ApiException("validation_error", 400, "فلتر الصنف النشط غير صالح.");
                                active = parsed;
                            }
                            result = _products.List(connection, active, query["search"]);
                            break;
                        case HttpRouteKind.ProductGet:
                            result = _products.Get(connection, route.Id);
                            break;
                        case HttpRouteKind.ProductCreate:
                            var createInput = ReadJson(context);
                            var createKey = GetRequestKey(context, createInput);
                            result = _products.Create(connection, createInput, createKey);
                            break;
                        case HttpRouteKind.ProductUpdate:
                            var updateInput = ReadJson(context);
                            var updateKey = GetRequestKey(context, updateInput);
                            result = _products.Update(connection, route.Id, updateInput, updateKey);
                            break;
                        case HttpRouteKind.ProductActive:
                            var activeInput = ReadJson(context);
                            var activeKey = GetRequestKey(context, activeInput);
                            object activeValue;
                            if (!activeInput.TryGetValue("isActive", out activeValue) &&
                                !activeInput.TryGetValue("active", out activeValue))
                                throw new ApiException("validation_error", 400, "حالة الصنف مطلوب.");
                            bool activeParsed;
                            if (!bool.TryParse(Convert.ToString(activeValue), out activeParsed))
                                throw new ApiException("validation_error", 400, "حالة الصنف غير صالحة.");
                            result = _products.SetActive(connection, route.Id, activeParsed, activeKey);
                            break;
                        case HttpRouteKind.ProductReplenish:
                            var replenishInput = ReadJson(context);
                            var replenishKey = GetRequestKey(context, replenishInput);
                            object quantityValue;
                            if (!replenishInput.TryGetValue("quantity", out quantityValue))
                                throw new ApiException("validation_error", 400, "كمية التزويد مطلوبة.");
                            long quantity;
                            if (!long.TryParse(Convert.ToString(quantityValue), out quantity))
                                throw new ApiException("validation_error", 400, "كمية التزويد يجب أن تكون عددًا صحيحًا موجبًا.");
                            object dateValue;
                            if (!replenishInput.TryGetValue("operationalDateKey", out dateValue))
                                throw new ApiException("validation_error", 400, "التاريخ التشغيلي مطلوب.");
                            result = _products.Replenish(connection, route.Id, quantity, Convert.ToString(dateValue), replenishKey);
                            break;
                        case HttpRouteKind.ProductMovements:
                            result = _products.Movements(connection, route.Id);
                            break;
                        case HttpRouteKind.ProductBalance:
                            result = _products.Balance(connection, route.Id);
                            break;
                        case HttpRouteKind.ProductLots:
                            result = _products.Lots(connection, route.Id);
                            break;
                    }
                    WriteResponse(context, HttpStatusCode.OK, "application/json; charset=utf-8", JsonResponse.Serialize(result));
                }
            }
            catch (ApiException exception)
            {
                Write(context, (HttpStatusCode)exception.StatusCode, exception.ErrorCode, exception.Message);
            }
            catch (SQLiteException exception)
            {
                RuntimeLog.Error("Product/inventory HTTP request", exception);
                Write(context, HttpStatusCode.BadRequest, "validation_error", "بيانات العملية غير صالحة.");
            }
            catch (Exception exception)
            {
                RuntimeLog.Error("Product/inventory HTTP request", exception);
                Write(context, HttpStatusCode.InternalServerError, "internal_error", "An internal server error occurred.");
            }
        }

        private static Dictionary<string, object> ReadJson(HttpListenerContext context)
        {
            using (var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
            {
                var json = reader.ReadToEnd();
                var value = JsonResponse.Deserialize(json);
                var result = value as Dictionary<string, object>;
                if (result == null)
                    throw new ApiException("validation_error", 400, "محتوى JSON غير صالح.");
                return result;
            }
        }

        private static NameValueCollection ParseQuery(string queryString)
        {
            var result = new NameValueCollection();
            if (string.IsNullOrEmpty(queryString)) return result;
            var query = queryString.TrimStart('?');
            foreach (var part in query.Split('&'))
            {
                if (string.IsNullOrEmpty(part)) continue;
                var equals = part.IndexOf('=');
                var name = equals < 0 ? part : part.Substring(0, equals);
                var value = equals < 0 ? "" : part.Substring(equals + 1);
                name = Uri.UnescapeDataString(name.Replace("+", " "));
                value = Uri.UnescapeDataString(value.Replace("+", " "));
                result[name] = value;
            }
            return result;
        }

        private static string GetRequestKey(HttpListenerContext context, Dictionary<string, object> input)
        {
            var headerKey = context.Request.Headers["X-Request-Key"];
            if (!string.IsNullOrWhiteSpace(headerKey)) return headerKey.Trim();
            object requestKey;
            if (input.TryGetValue("requestKey", out requestKey) && requestKey != null)
                return Convert.ToString(requestKey).Trim();
            if (input.TryGetValue("RequestKey", out requestKey) && requestKey != null)
                return Convert.ToString(requestKey).Trim();
            return null;
        }

        private static void Write(HttpListenerContext context, HttpStatusCode status, string error, string message)
        {
            WriteResponse(context, status, "application/json; charset=utf-8", JsonResponse.Error(error, message));
        }

        private static void WriteResponse(HttpListenerContext context, HttpStatusCode status, string contentType, string body)
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            context.Response.StatusCode = (int)status;
            context.Response.ContentType = contentType;
            context.Response.ContentLength64 = bytes.Length;
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            context.Response.Close();
        }

        public void Dispose()
        {
            Stop();
            _listener.Close();
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;
            try { _listener.Stop(); } catch { }
        }
    }
}
