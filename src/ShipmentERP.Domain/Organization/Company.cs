using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Organization;

public sealed class Company : AuditableEntity
{
    public string Name { get; private set; } = default!;
    public string? TaxNumber { get; private set; }
    public string BaseCurrency { get; private set; } = default!;

    private Company() { }

    public static Company Create(string name, string baseCurrency, string? taxNumber = null) => new()
    {
        Name = Guard.NotEmpty(name, "Company.Name"),
        BaseCurrency = Guard.NotEmpty(baseCurrency, "Company.BaseCurrency", 3).ToUpperInvariant(),
        TaxNumber = Guard.Optional(taxNumber, "Company.TaxNumber", 50)
    };
}
