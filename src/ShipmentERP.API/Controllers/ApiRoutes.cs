namespace ShipmentERP.API.Controllers;

/// <summary>Route templates of the HTTP API. Every segment is defined once and reused by the controllers.</summary>
internal static class ApiRoutes
{
    private const string Separator = "/";

    public const string Root = "api";
    public const string Controller = Root + Separator + "[controller]";
    public const string Health = Separator + "health";

    public const string Id = "{id:guid}";
    private const string LineId = "{lineId:guid}";

    // Collections addressed with an explicit route (multi-word resource names).
    public const string ShipmentRequests = Root + Separator + "shipment-requests";
    public const string SalesOrders = Root + Separator + "sales-orders";

    // Organization & administration
    public const string Departments = "departments";
    public const string Employees = "employees";
    public const string Drivers = "drivers";
    public const string AuditLogs = "audit-logs";

    // Auth
    public const string Login = "login";
    public const string Me = "me";
    public const string Users = "users";

    // Approvals
    public const string Pending = "pending";
    public const string Approve = Id + Separator + "approve";
    public const string Reject = Id + Separator + "reject";

    // Customers
    public const string Contacts = Id + Separator + "contacts";
    public const string Activate = Id + Separator + "activate";
    public const string Deactivate = Id + Separator + "deactivate";

    // Quotations & orders
    public const string Lines = Id + Separator + "lines";
    public const string Line = Lines + Separator + LineId;
    public const string Submit = Id + Separator + "submit";
    public const string Revise = Id + Separator + "revise";
    public const string ConvertToOrder = Id + Separator + "convert-to-order";
    public const string Cancel = Id + Separator + "cancel";

    // Shipments
    public const string RequireExternalCarrier = Id + Separator + "require-external-carrier";
    public const string Assign = Id + Separator + "assign";
    public const string Dispatch = Id + Separator + "dispatch";
    public const string Status = Id + Separator + "status";
    public const string Delay = Id + Separator + "delay";
    public const string Deliver = Id + Separator + "deliver";

    // Vendors
    public const string Block = Id + Separator + "block";

    // Procurement
    private const string QuotationId = "{quotationId:guid}";
    public const string PurchaseRequests = Root + Separator + "purchase-requests";
    public const string PurchaseOrders = Root + Separator + "purchase-orders";
    public const string Quotations = Id + Separator + "quotations";
    public const string SelectQuotation = Quotations + Separator + QuotationId + Separator + "select";
    public const string RequestQuotes = Id + Separator + "request-quotes";

    // Finance
    public const string CustomerInvoices = Root + Separator + "customer-invoices";
    public const string VendorInvoices = Root + Separator + "vendor-invoices";
    public const string Shipments = Root + Separator + "shipments";
    public const string Payments = Id + Separator + "payments";
    public const string Profitability = Id + Separator + "profitability";
}
