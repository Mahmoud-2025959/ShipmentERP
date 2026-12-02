namespace ShipmentERP.Infrastructure.Persistence;

/// <summary>
/// One SQL schema per module. It makes table ownership explicit in a single database
/// and is the first step if a module is ever extracted into its own service.
/// </summary>
internal static class Schemas
{
    public const string Organization = "org";
    public const string Crm = "crm";
    public const string Sales = "sales";
    public const string Operations = "ops";
    public const string Vendors = "vendor";
    public const string Approvals = "approval";
    public const string Procurement = "proc";
    public const string Finance = "fin";
    public const string Notifications = "ntf";
    public const string Warehouse = "wh";
    public const string Audit = "audit";
    public const string Outbox = "outbox";
    public const string Identity = "identity";
    public const string Numbering = "numbering";
    public const string Default = "dbo";
}
