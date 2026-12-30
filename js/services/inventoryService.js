(function (global) {
  "use strict";

  var api = global.PepsiApp.apiClient;
  var operationalDate = global.PepsiApp.operationalDateService;

  function productPath(productId) {
    return "/products/" + encodeURIComponent(productId);
  }

  function mapProduct(product, balance) {
    return {
      id: String(product.productId),
      code: product.code,
      name: product.name,
      unit: product.displayUnit,
      purchasePriceCents: product.purchasePricePiasters,
      salePriceCents: product.salePricePiasters,
      lowStockThresholdMilli: product.lowStockThresholdMilli,
      active: product.isActive,
      createdAt: product.createdAtUtc,
      updatedAt: product.updatedAtUtc,
      stockQuantityMilli: balance ? api.unitsToMilli(balance.totalProductBalance, "رصيد الصنف") : 0
    };
  }

  function getProducts() {
    return api.get("/products").then(function (products) {
      return Promise.all(products.map(function (product) {
        return api.get(productPath(product.productId) + "/inventory-balance").then(function (balance) {
          return mapProduct(product, balance);
        });
      }));
    });
  }

  function createProductPayload(input) {
    var openingQuantityMilli = api.toMilliQuantity(input.openingQuantity, "الرصيد الافتتاحي");
    return {
      code: input.code,
      name: input.name,
      unit: input.unit,
      purchasePricePiasters: api.toPiasters(input.purchasePrice, "سعر الشراء"),
      salePricePiasters: api.toPiasters(input.salePrice, "سعر البيع"),
      lowStockThresholdMilli: api.toMilliQuantity(input.lowStockThreshold || "0", "حد تنبيه انخفاض المخزون"),
      openingQuantity: api.toWholeUnitsFromMilli(openingQuantityMilli, "الرصيد الافتتاحي"),
      operationalDateKey: operationalDate.getOperationalTimestamp()
    };
  }

  function updateProductPayload(input) {
    return {
      code: input.code,
      name: input.name,
      displayUnit: input.unit,
      purchasePricePiasters: api.toPiasters(input.purchasePrice, "سعر الشراء"),
      salePricePiasters: api.toPiasters(input.salePrice, "سعر البيع"),
      lowStockThresholdMilli: api.toMilliQuantity(input.lowStockThreshold || "0", "حد تنبيه انخفاض المخزون")
    };
  }

  function addProduct(input, requestKey) {
    return api.post("/products", createProductPayload(input), requestKey);
  }

  function updateProduct(productId, input, requestKey) {
    return api.put(productPath(productId), updateProductPayload(input), requestKey);
  }

  function setActive(productId, active, requestKey) {
    return api.patch(productPath(productId) + "/active", { isActive: active }, requestKey);
  }

  function replenishStock(productId, inputQuantity, requestKey) {
    var quantityMilli = api.toMilliQuantity(inputQuantity, "كمية التزويد");
    return api.post(productPath(productId) + "/replenishments", {
      quantity: api.toWholeUnitsFromMilli(quantityMilli, "كمية التزويد"),
      operationalDateKey: operationalDate.getOperationalTimestamp()
    }, requestKey);
  }

  function getMovements(productId) {
    return api.get(productPath(productId) + "/inventory-movements").then(function (movements) {
      return movements.map(function (movement) {
        var type = String(movement.movementType || "").toUpperCase();
        if (type === "OPENING") type = "opening";
        else if (type === "RECEIPT") type = "stock_replenishment";
        else if (type === "LOAD") type = movement.referenceType === "TRIP_RESTOCK"
          ? "trip_replenishment" : "trip_issue";
        else if (type === "VEHICLE_RETURN") type = "trip_return";
        else type = type.toLowerCase();
        return {
          id: String(movement.inventoryEventId),
          type: type,
          quantityMilli: api.unitsToMilli(movement.quantity, "كمية الحركة"),
          reference: movement.referenceId,
          createdAt: movement.createdAtUtc
        };
      });
    });
  }

  global.PepsiApp.inventoryService = {
    addProduct: addProduct,
    updateProduct: updateProduct,
    setActive: setActive,
    replenishStock: replenishStock,
    getProducts: getProducts,
    getMovements: getMovements
  };
}(window));
