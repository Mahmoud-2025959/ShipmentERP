using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.ValueObjects;

/// <summary>Field names and sizes of <see cref="Address"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class AddressFields
{
    public static readonly TextField Line1 = TextField.Of<Address>(nameof(Address.Line1), FieldLengths.AddressLine);
    public static readonly TextField City = TextField.Of<Address>(nameof(Address.City), FieldLengths.ShortName);
    public static readonly TextField Country = TextField.Of<Address>(nameof(Address.Country), FieldLengths.ShortName);
    public static readonly TextField PostalCode = TextField.Of<Address>(nameof(Address.PostalCode), FieldLengths.PostalCode);
}
