namespace ShipmentERP.IntegrationTests.Infrastructure;

/// <summary>API routes used by the scenarios, built in one place.</summary>
public static class ApiPaths
{
    private const string Root = "api/";

    public const string Customers = Root + "customers";
    public const string ShipmentRequests = Root + "shipment-requests";
    public const string Quotations = Root + "quotations";
    public const string SalesOrders = Root + "sales-orders";
    public const string Shipments = Root + "shipments";
    public const string PurchaseRequests = Root + "purchase-requests";
    public const string PurchaseOrders = Root + "purchase-orders";
    public const string Approvals = Root + "approvals";
    public const string Drivers = Root + "drivers";
    public const string Vendors = Root + "vendors";
    public const string Warehouses = Root + "warehouses";
    public const string InventoryItems = Root + "inventory-items";
    public const string CustomerInvoices = Root + "customer-invoices";
    public const string VendorInvoices = Root + "vendor-invoices";
    public const string AuditLogs = Root + "audit-logs";
    public const string ExecutiveDashboard = Root + "dashboards/executive";
    public const string FinanceDashboard = Root + "dashboards/finance";
    public const string DashboardShipments = Root + "dashboards/shipments";
    public const string ApprovalPolicies = Root + "approval-policies";

    public static string Of(string collection, Guid id, string? action = null) =>
        action is null ? $"{collection}/{id}" : $"{collection}/{id}/{action}";

    public static string Query(string path, params (string Name, object? Value)[] parameters) =>
        path + "?" + string.Join("&", parameters.Where(p => p.Value is not null).Select(p => $"{p.Name}={Uri.EscapeDataString(p.Value!.ToString()!)}"));
}

/// <summary>Action segments of the API.</summary>
public static class ApiActions
{
    public const string Submit = "submit";
    public const string Approve = "approve";
    public const string RequireExternalCarrier = "require-external-carrier";
    public const string RequestQuotes = "request-quotes";
    public const string Assign = "assign";
    public const string Receipts = "receipts";
    public const string Availability = "availability";
    public const string Dispatches = "dispatches";
    public const string Status = "status";
    public const string Deliver = "deliver";
    public const string Payments = "payments";
    public const string Profitability = "profitability";
    public const string Losses = "losses";

    public static string SelectQuotation(Guid quotationId) => $"quotations/{quotationId}/select";
}

/// <summary>Query-string parameter names.</summary>
public static class QueryParameters
{
    public const string Search = "search";
    public const string CustomerId = "customerId";
    public const string ShipmentId = "shipmentId";
    public const string CarrierVendorId = "carrierVendorId";
    public const string PageSize = "pageSize";
    public const string Metric = "metric";
}
