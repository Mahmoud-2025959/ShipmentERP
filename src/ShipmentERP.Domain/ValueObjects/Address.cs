using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.ValueObjects;

public sealed record Address
{
    private const string DisplaySeparator = ", ";

    public string Line1 { get; private init; } = default!;
    public string City { get; private init; } = default!;
    public string Country { get; private init; } = default!;
    public string? PostalCode { get; private init; }

    private Address() { }

    public static Address Create(string line1, string city, string country, string? postalCode = null) => new()
    {
        Line1 = Guard.NotEmpty(line1, AddressFields.Line1),
        City = Guard.NotEmpty(city, AddressFields.City),
        Country = Guard.NotEmpty(country, AddressFields.Country),
        PostalCode = Guard.Optional(postalCode, AddressFields.PostalCode)
    };

    public override string ToString() => string.Join(DisplaySeparator, Line1, City, Country);
}
