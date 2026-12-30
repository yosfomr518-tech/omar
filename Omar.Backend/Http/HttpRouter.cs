using System;

namespace Omar.Backend.Http
{
    internal sealed class HttpRouter
    {
        public HttpRouteResult Route(string method, string absolutePath)
        {
            if (string.IsNullOrWhiteSpace(method) ||
                string.IsNullOrWhiteSpace(absolutePath))
            {
                return new HttpRouteResult(HttpRouteKind.NotFound);
            }

            if (!string.Equals(absolutePath, "/api/health", StringComparison.OrdinalIgnoreCase))
            {
                var company = RouteCompany(method, absolutePath);
                if (company.Kind != HttpRouteKind.NotFound) return company;
                var pledge = RoutePledges(method, absolutePath);
                if (pledge.Kind != HttpRouteKind.NotFound) return pledge;
                var expensesAndReports = RouteExpensesAndReports(method, absolutePath);
                if (expensesAndReports.Kind != HttpRouteKind.NotFound) return expensesAndReports;
                var customer = RouteCustomers(method, absolutePath);
                if (customer.Kind != HttpRouteKind.NotFound) return customer;
                var fleet = RouteFleet(method, absolutePath);
                if (fleet.Kind != HttpRouteKind.NotFound) return fleet;
                return RouteProducts(method, absolutePath);
            }

            if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
            {
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }

            return new HttpRouteResult(HttpRouteKind.Health);
        }

        private static HttpRouteResult RoutePledges(string method, string path)
        {
            if (string.Equals(path, "/api/pledges", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.PledgeList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.PledgeCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }

            const string prefix = "/api/pledges/";
            if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.NotFound);
            var suffix = path.Substring(prefix.Length);
            var slash = suffix.IndexOf('/');
            long id;
            if (!long.TryParse(slash < 0 ? suffix : suffix.Substring(0, slash), out id) || id <= 0)
                return new HttpRouteResult(HttpRouteKind.NotFound);
            var action = slash < 0 ? null : suffix.Substring(slash + 1);
            if (string.Equals(action, "settle", StringComparison.OrdinalIgnoreCase) &&
                method.Equals("POST", StringComparison.OrdinalIgnoreCase))
                return new HttpRouteResult(HttpRouteKind.PledgeSettle, id);
            return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
        }

        private static HttpRouteResult RouteExpensesAndReports(string method, string path)
        {
            if (string.Equals(path, "/api/expense-people", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.ExpensePersonList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.ExpensePersonCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(path, "/api/expense-transactions", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.ExpenseTransactionList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.ExpenseTransactionCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(path, "/api/expense-categories", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.ExpenseCategoryList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.ExpenseCategoryCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(path, "/api/expenses", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.ExpenseList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.ExpenseCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(path, "/api/reports/summary", StringComparison.OrdinalIgnoreCase))
                return method.Equals("GET", StringComparison.OrdinalIgnoreCase)
                    ? new HttpRouteResult(HttpRouteKind.ReportSummary)
                    : new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            if (string.Equals(path, "/api/reports/daily", StringComparison.OrdinalIgnoreCase))
                return method.Equals("GET", StringComparison.OrdinalIgnoreCase)
                    ? new HttpRouteResult(HttpRouteKind.ReportDaily)
                    : new HttpRouteResult(HttpRouteKind.MethodNotAllowed);

            var prefixes = new[]
            {
                "/api/expense-people/",
                "/api/expense-transactions/",
                "/api/expense-categories/",
                "/api/expenses/"
            };
            foreach (var prefix in prefixes)
            {
                if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                var suffix = path.Substring(prefix.Length);
                var slash = suffix.IndexOf('/');
                long id;
                if (!long.TryParse(slash < 0 ? suffix : suffix.Substring(0, slash), out id) || id <= 0)
                    return new HttpRouteResult(HttpRouteKind.NotFound);
                var sub = slash < 0 ? null : suffix.Substring(slash + 1);
                if (string.Equals(prefix, "/api/expense-people/", StringComparison.OrdinalIgnoreCase))
                {
                    if (sub == null && method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.ExpensePersonGet, id);
                    if (string.Equals(sub, "statement", StringComparison.OrdinalIgnoreCase) && method.Equals("GET", StringComparison.OrdinalIgnoreCase))
                        return new HttpRouteResult(HttpRouteKind.ExpensePersonStatement, id);
                }
                else if (string.Equals(prefix, "/api/expense-transactions/", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(sub, "reverse", StringComparison.OrdinalIgnoreCase) && method.Equals("POST", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ExpenseTransactionReverse, id);
                else if (string.Equals(prefix, "/api/expense-categories/", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(sub, "deactivate", StringComparison.OrdinalIgnoreCase) && method.Equals("POST", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ExpenseCategoryDeactivate, id);
                else if (string.Equals(prefix, "/api/expenses/", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(sub, "reverse", StringComparison.OrdinalIgnoreCase) && method.Equals("POST", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ExpenseReverse, id);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            return new HttpRouteResult(HttpRouteKind.NotFound);
        }

        private static HttpRouteResult RouteCompany(string method, string path)
        {
            if (string.Equals(path, "/api/company/summary", StringComparison.OrdinalIgnoreCase))
                return method.Equals("GET", StringComparison.OrdinalIgnoreCase)
                    ? new HttpRouteResult(HttpRouteKind.CompanySummary)
                    : new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            if (string.Equals(path, "/api/company/purchase-orders", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.CompanyPurchaseOrderList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.CompanyPurchaseOrderCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (path.StartsWith("/api/company/purchase-orders/", StringComparison.OrdinalIgnoreCase))
            {
                long id;
                if (!long.TryParse(path.Substring("/api/company/purchase-orders/".Length), out id) || id <= 0)
                    return new HttpRouteResult(HttpRouteKind.NotFound);
                return method.Equals("GET", StringComparison.OrdinalIgnoreCase)
                    ? new HttpRouteResult(HttpRouteKind.CompanyPurchaseOrderGet, id)
                    : new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(path, "/api/company/bonuses", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.CompanyBonusList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.CompanyBonusCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(path, "/api/company/payments", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.CompanyPaymentList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.CompanyPaymentCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            return new HttpRouteResult(HttpRouteKind.NotFound);
        }

        private static HttpRouteResult RouteCustomers(string method, string path)
        {
            if (string.Equals(path, "/api/customers", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.CustomerList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.CustomerCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (path.StartsWith("/api/customers/", StringComparison.OrdinalIgnoreCase))
            {
                var suffix = path.Substring("/api/customers/".Length);
                var slash = suffix.IndexOf('/');
                long id;
                if (!long.TryParse(slash < 0 ? suffix : suffix.Substring(0, slash), out id) || id <= 0)
                    return new HttpRouteResult(HttpRouteKind.NotFound);
                var sub = slash < 0 ? null : suffix.Substring(slash + 1);
                if (sub == null)
                {
                    if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.CustomerGet, id);
                    if (method.Equals("PUT", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.CustomerUpdate, id);
                }
                if (sub != null && sub.Equals("active", StringComparison.OrdinalIgnoreCase) && method.Equals("PATCH", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.CustomerActive, id);
            }
            if (path.StartsWith("/api/trips/", StringComparison.OrdinalIgnoreCase))
            {
                var suffix = path.Substring("/api/trips/".Length);
                var slash = suffix.IndexOf('/');
                long id;
                if (!long.TryParse(slash < 0 ? suffix : suffix.Substring(0, slash), out id) || id <= 0)
                    return new HttpRouteResult(HttpRouteKind.NotFound);
                var sub = slash < 0 ? null : suffix.Substring(slash + 1);
                if (sub != null && sub.Equals("customer-invoices", StringComparison.OrdinalIgnoreCase) && method.Equals("POST", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.TripInvoiceSave, id);
                if (sub != null && sub.Equals("close", StringComparison.OrdinalIgnoreCase) && method.Equals("POST", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.TripClose, id);
            }
            return new HttpRouteResult(HttpRouteKind.NotFound);
        }

        private static HttpRouteResult RouteFleet(string method, string path)
        {
            if (string.Equals(path, "/api/vehicles", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.VehicleList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.VehicleCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(path, "/api/drivers", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.DriverList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.DriverCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(path, "/api/trips", StringComparison.OrdinalIgnoreCase))
            {
                if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.TripList);
                if (method.Equals("POST", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.TripCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }

            foreach (var prefix in new[] { "/api/vehicles/", "/api/drivers/" })
            {
                if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                var suffix = path.Substring(prefix.Length);
                long id;
                var slash = suffix.IndexOf('/');
                var idText = slash < 0 ? suffix : suffix.Substring(0, slash);
                if (!long.TryParse(idText, out id) || id <= 0) return new HttpRouteResult(HttpRouteKind.NotFound);
                var sub = slash < 0 ? null : suffix.Substring(slash + 1);
                if (sub == null)
                {
                    if (prefix.Contains("vehicles"))
                    {
                        if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.VehicleGet, id);
                        if (method.Equals("PUT", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.VehicleUpdate, id);
                    }
                    else
                    {
                        if (method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.DriverGet, id);
                        if (method.Equals("PUT", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.DriverUpdate, id);
                    }
                    return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
                }
                if (sub.Equals("active", StringComparison.OrdinalIgnoreCase) && method.Equals("PATCH", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(prefix.Contains("vehicles") ? HttpRouteKind.VehicleActive : HttpRouteKind.DriverActive, id);
            }

            if (path.StartsWith("/api/trips/", StringComparison.OrdinalIgnoreCase))
            {
                var suffix = path.Substring("/api/trips/".Length);
                var slash = suffix.IndexOf('/');
                long id;
                if (!long.TryParse(slash < 0 ? suffix : suffix.Substring(0, slash), out id) || id <= 0)
                    return new HttpRouteResult(HttpRouteKind.NotFound);
                var sub = slash < 0 ? null : suffix.Substring(slash + 1);
                if (sub == null && method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return new HttpRouteResult(HttpRouteKind.TripGet, id);
                if (sub != null && sub.Equals("restocks", StringComparison.OrdinalIgnoreCase) && method.Equals("POST", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.TripRestock, id);
                if (sub != null && sub.Equals("return", StringComparison.OrdinalIgnoreCase) && method.Equals("POST", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.TripReturn, id);
            }
            return new HttpRouteResult(HttpRouteKind.NotFound);
        }

        private static HttpRouteResult RouteProducts(string method, string path)
        {
            if (string.Equals(path, "/api/products", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ProductList);
                if (string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ProductCreate);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }

            if (!path.StartsWith("/api/products/", StringComparison.OrdinalIgnoreCase))
                return new HttpRouteResult(HttpRouteKind.NotFound);

            var suffix = path.Substring("/api/products/".Length);
            var slash = suffix.IndexOf('/');
            var idText = slash < 0 ? suffix : suffix.Substring(0, slash);
            long id;
            if (!long.TryParse(idText, out id) || id <= 0)
                return new HttpRouteResult(HttpRouteKind.NotFound);
            var subaction = slash < 0 ? null : suffix.Substring(slash + 1);

            if (subaction == null)
            {
                if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ProductGet, id);
                if (string.Equals(method, "PUT", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ProductUpdate, id);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(subaction, "active", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(method, "PATCH", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ProductActive, id);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(subaction, "replenishments", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ProductReplenish, id);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(subaction, "inventory-movements", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ProductMovements, id);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(subaction, "inventory-balance", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ProductBalance, id);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            if (string.Equals(subaction, "lots", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
                    return new HttpRouteResult(HttpRouteKind.ProductLots, id);
                return new HttpRouteResult(HttpRouteKind.MethodNotAllowed);
            }
            return new HttpRouteResult(HttpRouteKind.NotFound);
        }
    }

    internal enum HttpRouteKind
    {
        Health,
        NotFound,
        MethodNotAllowed,
        ProductList,
        ProductGet,
        ProductCreate,
        ProductUpdate,
        ProductActive,
        ProductReplenish,
        ProductMovements,
        ProductBalance,
        ProductLots,
        VehicleList,
        VehicleGet,
        VehicleCreate,
        VehicleUpdate,
        VehicleActive,
        DriverList,
        DriverGet,
        DriverCreate,
        DriverUpdate,
        DriverActive,
        TripList,
        TripGet,
        TripCreate,
        TripRestock,
        TripReturn,
        CustomerList,
        CustomerGet,
        CustomerCreate,
        CustomerUpdate,
        CustomerActive,
        TripInvoiceSave,
        TripClose,
        CompanySummary,
        CompanyPurchaseOrderList,
        CompanyPurchaseOrderGet,
        CompanyPurchaseOrderCreate,
        CompanyBonusList,
        CompanyBonusCreate,
        CompanyPaymentList,
        CompanyPaymentCreate,
        ExpensePersonList,
        ExpensePersonGet,
        ExpensePersonCreate,
        ExpensePersonStatement,
        ExpenseTransactionList,
        ExpenseTransactionCreate,
        ExpenseTransactionReverse,
        ExpenseCategoryList,
        ExpenseCategoryCreate,
        ExpenseCategoryDeactivate,
        ExpenseList,
        ExpenseCreate,
        ExpenseReverse,
        ReportSummary,
        ReportDaily,
        PledgeList,
        PledgeCreate,
        PledgeSettle
    }

    internal sealed class HttpRouteResult
    {
        public HttpRouteKind Kind { get; private set; }
        public long Id { get; private set; }

        public HttpRouteResult(HttpRouteKind kind)
        {
            Kind = kind;
        }

        public HttpRouteResult(HttpRouteKind kind, long id)
        {
            Kind = kind;
            Id = id;
        }
    }
}
