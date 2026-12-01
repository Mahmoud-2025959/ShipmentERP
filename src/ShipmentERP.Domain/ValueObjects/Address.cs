using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.ValueObjects;

public sealed record Address
{
    public string Line1 { get; private init; } = default!;
    public string City { get; private init; } = default!;
    public string Country { get; private init; } = default!;
    public string? PostalCode { get; private init; }

    private Address() { }

    public static Address Create(string line1, string city, string country, string? postalCode = null) => new()
    {
        Line1 = Guard.NotEmpty(line1, "Address.Line1"),
        City = Guard.NotEmpty(city, "Address.City", 100),
        Country = Guard.NotEmpty(country, "Address.Country", 100),
        PostalCode = Guard.Optional(postalCode, "Address.PostalCode", 20)
    };

    public override string ToString() => $"{Line1}, {City}, {Country}";
}
