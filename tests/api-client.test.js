const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const test = require("node:test");
const vm = require("node:vm");

function loadApiClient(fetchImpl) {
  const context = { fetch: fetchImpl };
  context.window = context;
  const source = fs.readFileSync(path.join(__dirname, "..", "js", "apiClient.js"), "utf8");
  vm.runInNewContext(source, context, { filename: "js/apiClient.js" });
  return context.PepsiApp.apiClient;
}

function loadInventoryService(api) {
  const context = {
    PepsiApp: {
      apiClient: api,
      operationalDateService: {
        getOperationalTimestamp() {
          return "2026-10-19T00:00:00.000Z";
        }
      }
    }
  };
  context.window = context;
  const source = fs.readFileSync(
    path.join(__dirname, "..", "js", "services", "inventoryService.js"),
    "utf8"
  );
  vm.runInNewContext(source, context, { filename: "js/services/inventoryService.js" });
  return context.PepsiApp.inventoryService;
}

test("converts money and quantities exactly and rejects fractional whole-unit values", () => {
  const api = loadApiClient(() => Promise.reject(new Error("not used")));

  assert.equal(api.toPiasters("120.50"), 12050);
  assert.equal(api.toMilliQuantity("1.234"), 1234);
  assert.equal(api.toWholeUnitsFromMilli(12000), 12);
  assert.equal(api.unitsToMilli(12, "الرصيد"), 12000);
  assert.throws(() => api.toPiasters("1.234"), /لا تقريب/);
  assert.throws(() => api.toMilliQuantity("1.2345"), /لا تقريب/);
  assert.throws(() => api.toWholeUnitsFromMilli(1234, "الكمية"), /عددًا صحيحًا كاملًا/);
});

test("sends a stable request key in the API header", async () => {
  const requests = [];
  const api = loadApiClient((url, options) => {
    requests.push({ url, options });
    return Promise.resolve({
      ok: true,
      status: 200,
      text: () => Promise.resolve('{"productId":7}')
    });
  });

  await api.post("/products", { code: "P-7" }, "product-create-fixed-key");

  assert.equal(requests[0].url, "http://127.0.0.1:5080/api/products");
  assert.equal(requests[0].options.headers["X-Request-Key"], "product-create-fixed-key");
  assert.deepEqual(JSON.parse(requests[0].options.body), { code: "P-7" });
});

test("maps backend rejections and unavailable server to explicit Arabic errors", async () => {
  const rejectedApi = loadApiClient(() => Promise.resolve({
    ok: false,
    status: 409,
    text: () => Promise.resolve('{"error":"insufficient_warehouse_stock"}')
  }));
  const offlineApi = loadApiClient(() => Promise.reject(new Error("offline")));

  await assert.rejects(
    rejectedApi.post("/products/1/replenishments", {}, "request-key"),
    (error) => error.code === "insufficient_warehouse_stock" && /الرصيد المتاح/.test(error.message)
  );
  await assert.rejects(
    offlineApi.get("/products"),
    (error) => error.code === "server_unavailable" && /الخادم المحلي غير متاح/.test(error.message)
  );
});

test("inventory adapter maps backend balances and sends integer-unit payloads", async () => {
  const calls = [];
  const api = loadApiClient(() => Promise.reject(new Error("network not expected")));
  api.get = (route) => {
    calls.push({ method: "GET", route });
    if (route === "/products") {
      return Promise.resolve([{
        productId: 7,
        code: "P-7",
        name: "مشروب",
        displayUnit: "كرتونة",
        purchasePricePiasters: 12050,
        salePricePiasters: 14500,
        lowStockThresholdMilli: 1250,
        isActive: true,
        createdAtUtc: "2026-10-19T00:00:00Z",
        updatedAtUtc: "2026-10-19T00:00:00Z"
      }]);
    }
    return Promise.resolve({ totalProductBalance: 12, warehouseBalance: 12, vehicleBalances: [] });
  };
  api.post = (route, body, requestKey) => {
    calls.push({ method: "POST", route, body, requestKey });
    return Promise.resolve({});
  };
  api.put = (route, body, requestKey) => {
    calls.push({ method: "PUT", route, body, requestKey });
    return Promise.resolve({});
  };
  api.patch = (route, body, requestKey) => {
    calls.push({ method: "PATCH", route, body, requestKey });
    return Promise.resolve({});
  };
  const service = loadInventoryService(api);

  const products = await service.getProducts();
  assert.equal(products[0].stockQuantityMilli, 12000);
  assert.equal(products[0].purchasePriceCents, 12050);
  assert.equal(products[0].lowStockThresholdMilli, 1250);
  await service.addProduct({
    code: "P-8",
    name: "جديد",
    unit: "كرتونة",
    purchasePrice: "12.50",
    salePrice: "15.00",
    openingQuantity: "12",
    lowStockThreshold: "1.25"
  }, "create-key");
  await service.replenishStock("7", "3", "replenish-key");
  await service.updateProduct("7", {
    code: "P-7",
    name: "معدل",
    unit: "عبوة",
    purchasePrice: "12.50",
    salePrice: "15.00",
    lowStockThreshold: "2.5"
  }, "update-key");
  await service.setActive("7", false, "active-key");

  assert.deepEqual(calls[0], { method: "GET", route: "/products" });
  assert.equal(calls[1].route, "/products/7/inventory-balance");
  assert.equal(calls[2].body.purchasePricePiasters, 1250);
  assert.equal(calls[2].body.openingQuantity, 12);
  assert.equal(calls[2].body.lowStockThresholdMilli, 1250);
  assert.equal(calls[2].requestKey, "create-key");
  assert.equal(calls[3].route, "/products/7/replenishments");
  assert.equal(calls[3].body.quantity, 3);
  assert.equal(calls[3].requestKey, "replenish-key");
  assert.equal(calls[4].route, "/products/7");
  assert.equal(calls[4].body.displayUnit, "عبوة");
  assert.equal(calls[4].body.lowStockThresholdMilli, 2500);
  assert.equal(calls[4].requestKey, "update-key");
  assert.equal(calls[5].route, "/products/7/active");
  assert.equal(calls[5].body.isActive, false);
  assert.equal(calls[5].requestKey, "active-key");

  assert.throws(
    () => service.addProduct({
      code: "P-9",
      name: "كسر",
      unit: "كرتونة",
      purchasePrice: "1",
      salePrice: "1",
      openingQuantity: "1.5",
      lowStockThreshold: "0"
    }, "fraction-key"),
    (error) => error.code === "validation_error"
  );
});