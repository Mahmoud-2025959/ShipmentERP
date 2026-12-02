using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Organization;

/// <summary>Field names and sizes of <see cref="Company"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class CompanyFields
{
    public static readonly TextField Name = TextField.Of<Company>(nameof(Company.Name), FieldLengths.Name);
    public static readonly TextField BaseCurrency = TextField.Of<Company>(nameof(Company.BaseCurrency), FieldLengths.CurrencyCode);
    public static readonly TextField TaxNumber = TextField.Of<Company>(nameof(Company.TaxNumber), FieldLengths.TaxNumber);
}
