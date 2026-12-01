namespace ShipmentERP.Application.Common.Security;

/// <summary>Business roles. Approval policies refer to these names.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string GeneralManager = "GeneralManager";
    public const string SalesAgent = "SalesAgent";
    public const string SalesManager = "SalesManager";
    public const string OperationsAgent = "OperationsAgent";
    public const string OperationsManager = "OperationsManager";
    public const string WarehouseClerk = "WarehouseClerk";
    public const string ProcurementOfficer = "ProcurementOfficer";
    public const string FinanceOfficer = "FinanceOfficer";
    public const string HrOfficer = "HrOfficer";

    public static readonly IReadOnlyCollection<string> All = new[]
    {
        Admin, GeneralManager, SalesAgent, SalesManager, OperationsAgent, OperationsManager,
        WarehouseClerk, ProcurementOfficer, FinanceOfficer, HrOfficer
    };
}
