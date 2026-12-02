using System.Reflection;

namespace ShipmentERP.Application.Common.Security;

/// <summary>
/// Fine-grained permissions. Endpoints require permissions (not roles), roles are just bundles of
/// permissions stored as role claims, so access rules can change without code changes.
/// </summary>
public static class Permissions
{
    public const string ClaimType = "permission";

    public const string CustomersRead = "customers.read";
    public const string CustomersWrite = "customers.write";
    public const string SalesRead = "sales.read";
    public const string SalesWrite = "sales.write";
    public const string ApprovalsRead = "approvals.read";
    public const string ApprovalsDecide = "approvals.decide";
    public const string ApprovalPoliciesManage = "approvals.policies.manage";
    public const string ShipmentsRead = "shipments.read";
    public const string ShipmentsWrite = "shipments.write";
    public const string WarehouseRead = "warehouse.read";
    public const string WarehouseWrite = "warehouse.write";
    public const string ProcurementRead = "procurement.read";
    public const string ProcurementWrite = "procurement.write";
    public const string VendorsRead = "vendors.read";
    public const string VendorsWrite = "vendors.write";
    public const string VendorsApprove = "vendors.approve";
    public const string FinanceRead = "finance.read";
    public const string FinanceWrite = "finance.write";
    public const string HrRead = "hr.read";
    public const string HrWrite = "hr.write";
    public const string DashboardExecutive = "dashboard.executive";
    public const string ReportsRead = "reports.read";
    public const string AuditRead = "audit.read";
    public const string AdminUsers = "admin.users";

    public static readonly IReadOnlyCollection<string> All = typeof(Permissions)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral && f.Name != nameof(ClaimType))
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToArray();

    /// <summary>Default permission bundles per role (seeded as role claims).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> ByRole = new Dictionary<string, string[]>
    {
        [Roles.Admin] = All.ToArray(),
        [Roles.GeneralManager] = new[]
        {
            CustomersRead, SalesRead, ApprovalsRead, ApprovalsDecide, ShipmentsRead, WarehouseRead, ProcurementRead,
            VendorsRead, VendorsApprove, FinanceRead, HrRead, DashboardExecutive, ReportsRead, AuditRead
        },
        [Roles.SalesAgent] = new[] { CustomersRead, CustomersWrite, SalesRead, SalesWrite, ShipmentsRead },
        [Roles.SalesManager] = new[] { CustomersRead, CustomersWrite, SalesRead, SalesWrite, ApprovalsRead, ApprovalsDecide, ShipmentsRead, ReportsRead },
        [Roles.OperationsAgent] = new[] { CustomersRead, SalesRead, ShipmentsRead, ShipmentsWrite, WarehouseRead, VendorsRead, HrRead },
        [Roles.OperationsManager] = new[]
        {
            CustomersRead, SalesRead, ShipmentsRead, ShipmentsWrite, WarehouseRead, WarehouseWrite, VendorsRead,
            ProcurementRead, ApprovalsRead, ApprovalsDecide, HrRead, ReportsRead
        },
        [Roles.WarehouseClerk] = new[] { ShipmentsRead, WarehouseRead, WarehouseWrite },
        [Roles.ProcurementOfficer] = new[] { ShipmentsRead, ProcurementRead, ProcurementWrite, VendorsRead, VendorsWrite },
        [Roles.FinanceOfficer] = new[]
        {
            CustomersRead, SalesRead, ShipmentsRead, VendorsRead, ProcurementRead, FinanceRead, FinanceWrite, ReportsRead,
            ApprovalsRead, ApprovalsDecide // approves vendor invoices (policy "Vendor invoices" → FinanceOfficer)
        },
        [Roles.HrOfficer] = new[] { HrRead, HrWrite }
    };
}
