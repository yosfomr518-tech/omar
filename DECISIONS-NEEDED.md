# Decisions Needed

## Phase gate

Phase 0 and Phase 1 are complete.
Phase 2 is complete: HTTP routing, JSON serialization, unified error envelopes, and source transport tests pass.
Phase 3 is complete: migration v3 is implemented and the live v2 database was upgraded to v3.
The live database backup is stored in the session files folder.
Phase 4 is complete: product and inventory APIs pass source and isolated HTTP acceptance tests.
Phase 5 is complete: vehicle/driver and trip loading/restock/return APIs pass source and isolated HTTP acceptance tests.
No close or settlement matching was implemented in Phase 5.
Phase 6 is complete: customer/invoice/close APIs pass source and isolated HTTP acceptance tests.
Phase 7 is complete: company purchase orders, bonus, company payments, company summaries, and history endpoints are implemented and covered by backend tests.
Implementation phases after Phase 1 must stop only at a specific open decision that blocks the affected operation.

## Unapproved §7 decisions

The conflict blocks D-01 through D-14 are approved by §7.0 and §7.2. The following gaps in §7.3 remain open:

- G-01: correction procedure for an approved purchase order containing an error.
- G-02: whether the company is always the sole supplier.
- G-03: net-profit scope: COGS only or including expenses, discounts, and returns.
- G-04: correction or cancellation mechanism for a saved or posted customer invoice.
- G-05: recovery flow after closing failure once the trip return is final and invoices are saved.
- G-06: vehicle and driver disablement policy.
- G-07: automatic customer creation within a trip and creation of a customer without an address.
- G-08: phone-number normalization rule before uniqueness checks.
- G-09: approved payment methods.
- G-10: movement ordering when operational dates and timestamps are equal.
- G-11: behavior for a disabled customer linked to an open trip.
- G-12: customer state at a historical operational date.
- G-13: reporting period for customer sales and collection cards.
- G-15: disposition of `backend/PHASE-5-0-FINANCIAL-DESIGN.md`.
- G-16: disposition and migration of existing `localStorage` data.
- G-17: source tests for the server; the test project needs rebuilding as source.
- G-18: opening cash-drawer balance.
- G-19: expenses and repayments of advances/pledges.
- G-20: invoice for a customer outside a trip.
- G-21: authentication and CORS.
- G-22: `HttpListener` URL ACL requirements on Windows 7 for a non-administrator account.

G-14 was resolved for Phase 7: company purchase orders are received directly into `MAIN-WAREHOUSE`, including their FIFO lots and location balances. Supplier identity and supplier-transfer handling remain open under G-02 and were not implemented.

## §8.3 quantity migration decision

Approved rule: `quantityMilli % 1000 != 0` rows must be rejected at import. They must not be rounded, truncated, estimated, or silently ignored.

Before migration, export `localStorage` and report:

- storage group,
- record identifier,
- stored fractional quantity,
- nearest two integer quantities.

The user must correct the fractional rows before import. The count of fractional rows is unknown until this export is measured.

## Frontend API binding — Phase 1: Inventory

- **Status:** Complete. The inventory module reads and writes through the local API; no inventory-screen localStorage fallback remains.
- **Endpoints used:** `GET /api/products`, `GET /api/products/{id}/inventory-balance`, `POST /api/products`, `PUT /api/products/{id}`, `PATCH /api/products/{id}/active`, `POST /api/products/{id}/replenishments`, and `GET /api/products/{id}/inventory-movements`.
- **Acceptance evidence:** The UI loaded the empty product list from a temporary backend database; create, update, activate/deactivate, replenishment, movement history, duplicate-code rejection, and API-offline error were exercised through the browser. The duplicate rejection showed the Arabic backend message and kept the list unchanged. All 95 frontend tests passed.
- **Visual/source checks:** Existing inventory layout and styles were left unchanged in this phase. `fetch` appears only in `js/apiClient.js`; the inventory module and API service contain no localStorage access.
- **Temporary unbound behavior:** Trips and Company still use the legacy local adapter until their screen phases; their product changes do not affect API inventory.

### UI-01: Low-stock threshold has no backend field

- **Status:** Approved by the user: add `lowStockThresholdMilli` as a nonnegative integer count of thousandths and return/accept it in product create, update, list, and detail. This is a narrow exception authorizing the corresponding backend migration and DTO change.
- **Evidence:** `js/modules/inventory.js` requires and edits `lowStockThreshold`; it uses `lowStockThresholdMilli` to mark a product as low-stock. The backend `ProductInventoryService` product DTOs (`ReadProduct`, `List`, and `Get`) do not return that field, and product create/update do not accept or persist it.
- **Resolution:** Use integer milli-units, preserving the existing 0.001 threshold precision without rounding.

### UI-02: Blank prices cannot round-trip through the product API

- **Status:** Resolved by user approval: purchase and sale prices will be required in the inventory form.
- **Evidence:** `js/services/inventoryService.js` treats a blank price as `null`, and `js/modules/inventory.js` displays null prices as `—`. Backend `ProductInventoryService.Create` and `Update` require integer `purchasePricePiasters` and `salePricePiasters`; product reads return integer values, with no nullable representation.
- **Resolution:** Require both prices in the existing form fields and send integer piasters. No price-schema change is authorized or needed.

### UI-03: Inventory API service is shared by unbound screens

- **Status:** Resolved. The inventory screen uses the API-backed service; Trips and Company keep the previous local adapter until their own phases.
- **Evidence:** `js/modules/trips.js` reads `inventoryService.getProducts()` while building a trip, replenishment form, and trip submission. `js/modules/purchases.js` reads it while building purchase lines. Both currently expect synchronous local state. Replacing `inventoryService` with the required async API adapter without updating those callers would break those screens before their phase; retaining local product reads in that shared service would keep a second source of truth.
- **Resolution:** Extracted the pre-existing local implementation to `js/services/legacyInventoryService.js` and redirected only the still-local Trips and Company callers to it. No workflow logic or visible UI changed.

### UI-04: Unbound screens depend on local product IDs

- **Status:** Resolved by user approval: extract the existing local adapter for Trips and Company, and move only Inventory to the API.
- **Evidence:** Trips uses product IDs from `inventoryService.getProducts()` in `tripService.createTrip` and replenishment forms. Company purchase lines use those IDs in `purchaseService`; both services still read and mutate the local state. An API-backed `inventoryService` cannot safely serve their product selectors by changing only the selector read to async.
- **Resolution:** `trips.js` and `purchases.js` now use `legacyInventoryService`; the Inventory screen and its service do not read or write localStorage. The legacy screens remain local until their scheduled phases.

### UI-05: Product reads tied to local business calculations

- **Status:** Not migrated in the Inventory phase; their existing local behavior is preserved.
- **Evidence:** The trip submission reads API-selected products then calls the local `tripService.createTrip`, which applies local inventory state and product identifiers. Company purchase submission similarly uses product identifiers in the local `purchaseService`. These are not safe read-only display callsites while their owning screens remain local.
- **Known temporary divergence:** Inventory API changes are not visible in local purchase selectors, and local company purchases do not affect API inventory. Trip selectors and workflows also remain local. Resolve each divergence when its screen is migrated; do not bridge writes or calculate balances in the UI.

### UI-06: Live database is not at the required migration predecessor

- **Status:** Resolved with user approval. The original database was backed up, upgraded from v3 through v5 after validation on a copy, then upgraded to v6 after a v5-to-v6 copy test. SQLite integrity check passed.

### UI-07: Browser origin and local API transport

- **Status:** Resolved with a local same-origin wrapper; no CORS or backend source changes.
- **Resolution:** `serve-local.js` serves the UI on `http://127.0.0.1:5080` and proxies `/api/*` to the backend on port `5081`. Start the backend with `--prefix http://127.0.0.1:5081/`, then run `node serve-local.js` and open `http://127.0.0.1:5080/#inventory`. `js/apiClient.js` remains the only browser API caller.
