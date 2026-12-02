using ShipmentERP.Application.Common.Security;

namespace ShipmentERP.IntegrationTests.Infrastructure;

/// <summary>The seeded users (one per role) and their shared demo password.</summary>
public static class DemoUsers
{
    public const string Password = "Passw0rd!";
    private const string Domain = "@nileexpress.test";

    public const string GeneralManager = "karim.fathy" + Domain;
    public const string SalesManager = "mona.adel" + Domain;
    public const string SalesAgent = "omar.saeed" + Domain;
    public const string OperationsManager = "hany.mostafa" + Domain;
    public const string OperationsAgent = "sara.nabil" + Domain;
    public const string WarehouseClerk = "youssef.ali" + Domain;
    public const string ProcurementOfficer = "dina.samir" + Domain;
    public const string FinanceOfficer = "ahmed.gamal" + Domain;
    public const string HrOfficer = "nour.hassan" + Domain;
    public const string Admin = "tarek.ibrahim" + Domain;

    /// <summary>Who to log in as to decide an approval routed to a role.</summary>
    public static readonly IReadOnlyDictionary<string, string> ByRole = new Dictionary<string, string>
    {
        [Roles.GeneralManager] = GeneralManager,
        [Roles.SalesManager] = SalesManager,
        [Roles.OperationsManager] = OperationsManager,
        [Roles.FinanceOfficer] = FinanceOfficer
    };
}
