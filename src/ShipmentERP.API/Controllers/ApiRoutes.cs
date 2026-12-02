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

    // Warehouse & Inventory
    public const string InventoryItems = Root + Separator + "inventory-items";
    public const string InventoryMovements = Root + Separator + "inventory-movements";
    public const string Availability = Id + Separator + "availability";
    public const string Receipts = Id + Separator + "receipts";
    public const string Dispatches = Id + Separator + "dispatches";
    public const string Losses = Id + Separator + "losses";

    // BI & reporting
    private const string ExportSegment = Separator + "export";
    public const string ExecutiveDashboard = "executive";
    public const string OperationsDashboard = "operations";
    public const string FinanceDashboard = "finance";
    public const string VendorDashboard = "vendors";
    public const string DashboardShipments = "shipments";
    public const string ExecutiveDashboardExport = ExecutiveDashboard + ExportSegment;
    public const string OperationsDashboardExport = OperationsDashboard + ExportSegment;
    public const string FinanceDashboardExport = FinanceDashboard + ExportSegment;
    public const string VendorDashboardExport = VendorDashboard + ExportSegment;
    public const string VendorEvaluations = Root + Separator + "vendor-evaluations";

    // HR
    public const string DepartmentsResource = Root + Separator + Departments;
    public const string EmployeesResource = Root + Separator + Employees;
    public const string DriversResource = Root + Separator + Drivers;
    public const string JobPositions = Root + Separator + "job-positions";
    public const string Transfer = Id + Separator + "transfer";
    public const string EmploymentStatus = Id + Separator + "employment-status";
    public const string License = Id + Separator + "license";
    public const string Overview = "overview";
    public const string CheckIn = "check-in";
    public const string CheckOut = "check-out";
    public const string Absences = "absences";

    // Agreements, communication history, approval administration
    public const string VendorContracts = Root + Separator + "vendor-contracts";
    public const string CustomerContracts = Root + Separator + "customer-contracts";
    public const string Rates = Id + Separator + "rates";
    public const string Terminate = Id + Separator + "terminate";
    public const string Performance = Id + Separator + "performance";
    public const string CustomerInteractions = "customer-interactions";
    public const string CustomerCommunicationHistory = "customers" + Separator + Id + Separator + "communication-history";
    public const string ApprovalPolicies = Root + Separator + "approval-policies";
}
