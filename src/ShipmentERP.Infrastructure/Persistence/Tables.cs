namespace ShipmentERP.Infrastructure.Persistence;

/// <summary>Table names. Each constant is its own name, so there is nothing to misspell.</summary>
internal static class Tables
{
    // org
    public const string Companies = nameof(Companies);
    public const string Departments = nameof(Departments);
    public const string JobPositions = nameof(JobPositions);
    public const string Employees = nameof(Employees);
    public const string Drivers = nameof(Drivers);

    // crm / vendor
    public const string Customers = nameof(Customers);
    public const string CustomerContacts = nameof(CustomerContacts);
    public const string Vendors = nameof(Vendors);

    // sales
    public const string ShipmentRequests = nameof(ShipmentRequests);
    public const string Quotations = nameof(Quotations);
    public const string QuotationLines = nameof(QuotationLines);
    public const string SalesOrders = nameof(SalesOrders);

    // ops
    public const string Shipments = nameof(Shipments);
    public const string ShipmentTracking = nameof(ShipmentTracking);
    public const string ShipmentAssignments = nameof(ShipmentAssignments);

    // approval / audit / outbox
    public const string ApprovalPolicies = nameof(ApprovalPolicies);
    public const string ApprovalRequests = nameof(ApprovalRequests);
    public const string ApprovalHistory = nameof(ApprovalHistory);
    public const string AuditLogs = nameof(AuditLogs);
    public const string OutboxMessages = nameof(OutboxMessages);

    // proc
    public const string PurchaseRequests = nameof(PurchaseRequests);
    public const string VendorQuotations = nameof(VendorQuotations);
    public const string PurchaseOrders = nameof(PurchaseOrders);
    public const string VendorEvaluations = nameof(VendorEvaluations);

    // HR, vendor and customer agreements
    public const string AttendanceRecords = nameof(AttendanceRecords);
    public const string VendorContracts = nameof(VendorContracts);
    public const string VendorServiceRates = nameof(VendorServiceRates);
    public const string CustomerContracts = nameof(CustomerContracts);
    public const string CustomerInteractions = nameof(CustomerInteractions);

    // fin
    public const string CustomerInvoices = nameof(CustomerInvoices);
    public const string VendorInvoices = nameof(VendorInvoices);
    public const string Payments = nameof(Payments);
    public const string Expenses = nameof(Expenses);

    // ntf
    public const string Notifications = nameof(Notifications);

    // wh
    public const string Warehouses = nameof(Warehouses);
    public const string InventoryItems = nameof(InventoryItems);
    public const string InventoryMovements = nameof(InventoryMovements);

    // identity
    public const string Users = nameof(Users);
    public const string Roles = nameof(Roles);
    public const string UserRoles = nameof(UserRoles);
    public const string UserClaims = nameof(UserClaims);
    public const string UserLogins = nameof(UserLogins);
    public const string UserTokens = nameof(UserTokens);
    public const string RoleClaims = nameof(RoleClaims);

    // EF Core
    public const string MigrationsHistory = "__EFMigrationsHistory";
}
