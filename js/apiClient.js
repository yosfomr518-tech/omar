(function (global) {
  "use strict";

  var apiBase = "http://127.0.0.1:5080/api";
  var errorMessages = {
    amount_overflow: "تجاوز المبلغ أو الرصيد الحد العددي المسموح.",
    duplicate_request: "هذا الطلب سُجّل من قبل بمحتوى مختلف.",
    inactive_entity: "المخزن الرئيسي غير متاح حاليًا.",
    inactive_product: "الصنف معطل ولا يمكن تزويده.",
    insufficient_warehouse_stock: "الرصيد المتاح في المخزن الرئيسي لا يكفي لهذه الكمية.",
    not_found: "السجل المطلوب غير موجود.",
    state_conflict: "حالة السجل لا تسمح بتنفيذ هذه العملية.",
    validation_error: "راجع البيانات المدخلة وحاول مرة أخرى.",
    internal_error: "تعذر تنفيذ الطلب بسبب خطأ داخلي في الخادم."
  };

  function makeError(code, message, status) {
    var error = new Error(message || errorMessages[code] || "تعذر تنفيذ الطلب.");
    error.code = code || "request_failed";
    error.status = status || 0;
    return error;
  }

  function request(method, path, body, requestKey) {
    var headers = { Accept: "application/json" };
    var options = { method: method, headers: headers };
    var url = apiBase + path;

    if (typeof body !== "undefined") {
      headers["Content-Type"] = "application/json";
      options.body = JSON.stringify(body);
    }
    if (requestKey) {
      headers["X-Request-Key"] = requestKey;
    } else if (method !== "GET") {
      return Promise.reject(makeError("validation_error", "مفتاح الطلب مطلوب لإتمام العملية.", 400));
    }

    return global.fetch(url, options).then(function (response) {
      if (response.status === 204) {
        if (!response.ok) {
          throw makeError("request_failed", "تعذر تنفيذ الطلب.", response.status);
        }
        return null;
      }

      return response.text().then(function (text) {
        var result;
        if (text) {
          try {
            result = JSON.parse(text);
          } catch (error) {
            throw makeError("invalid_response", "استجابة الخادم غير صالحة.", response.status);
          }
        }
        if (!response.ok) {
          var code = result && result.error;
          var message = result && result.message;
          throw makeError(code, message || errorMessages[code], response.status);
        }
        return result;
      });
    }).catch(function (error) {
      if (error && error.code) throw error;
      throw makeError("server_unavailable", "الخادم المحلي غير متاح. تأكد من تشغيله ثم حاول مرة أخرى.");
    });
  }

  function decimalParts(value, maxDecimals, label) {
    var text = typeof value === "number" ? String(value) : String(value || "").trim();
    var expression = new RegExp("^\\d+(?:\\.\\d{1," + maxDecimals + "})?$");
    var parts;
    var fraction;
    var whole;
    if (!expression.test(text)) {
      throw makeError("validation_error", label + " غير صالح؛ لا تقريب ولا حذف للأجزاء العشرية.");
    }
    parts = text.split(".");
    whole = Number(parts[0]);
    fraction = parts.length > 1 ? Number((parts[1] + new Array(maxDecimals + 1).join("0")).slice(0, maxDecimals)) : 0;
    return { whole: whole, fraction: fraction };
  }

  function toPiasters(value, label) {
    var parts = decimalParts(value, 2, label || "المبلغ");
    var amount = parts.whole * 100 + parts.fraction;
    if (!Number.isSafeInteger(amount)) {
      throw makeError("validation_error", "المبلغ خارج النطاق العددي المسموح.");
    }
    return amount;
  }

  function toMilliQuantity(value, label) {
    var parts = decimalParts(value, 3, label || "الكمية");
    var quantity = parts.whole * 1000 + parts.fraction;
    if (!Number.isSafeInteger(quantity)) {
      throw makeError("validation_error", "الكمية خارج النطاق العددي المسموح.");
    }
    return quantity;
  }

  function toWholeUnitsFromMilli(quantityMilli, label) {
    if (!Number.isSafeInteger(quantityMilli) || quantityMilli < 0 || quantityMilli % 1000 !== 0) {
      throw makeError("validation_error", (label || "الكمية") + " يجب أن تكون عددًا صحيحًا كاملًا؛ لن يتم تقريبها.");
    }
    return quantityMilli / 1000;
  }

  function unitsToMilli(quantity, label) {
    if (!Number.isSafeInteger(quantity) || quantity < 0 || !Number.isSafeInteger(quantity * 1000)) {
      throw makeError("validation_error", (label || "الكمية") + " المستلمة من الخادم غير صالحة.");
    }
    return quantity * 1000;
  }

  function createRequestKey(scope) {
    var random;
    if (global.crypto && typeof global.crypto.randomUUID === "function") {
      random = global.crypto.randomUUID();
    } else {
      random = Date.now().toString(36) + "-" + Math.floor(Math.random() * 0x100000000).toString(36);
    }
    return (scope || "request") + "-" + random;
  }

  global.PepsiApp = global.PepsiApp || {};
  global.PepsiApp.apiClient = {
    get: function (path) { return request("GET", path); },
    post: function (path, body, requestKey) { return request("POST", path, body, requestKey); },
    put: function (path, body, requestKey) { return request("PUT", path, body, requestKey); },
    patch: function (path, body, requestKey) { return request("PATCH", path, body, requestKey); },
    toPiasters: toPiasters,
    toMilliQuantity: toMilliQuantity,
    toWholeUnitsFromMilli: toWholeUnitsFromMilli,
    unitsToMilli: unitsToMilli,
    createRequestKey: createRequestKey
  };
}(window));