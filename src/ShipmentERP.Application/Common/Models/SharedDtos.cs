using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Application.Common.Models;

public sealed record AddressDto(string Line1, string City, string Country, string? PostalCode)
{
    public Address ToDomain() => Address.Create(Line1, City, Country, PostalCode);

    public static AddressDto From(Address a) => new(a.Line1, a.City, a.Country, a.PostalCode);
}

public sealed record CargoDto(string Description, decimal WeightKg, decimal VolumeCbm, int Pieces)
{
    public Cargo ToDomain() => Cargo.Create(Description, WeightKg, VolumeCbm, Pieces);

    public static CargoDto From(Cargo c) => new(c.Description, c.WeightKg, c.VolumeCbm, c.Pieces);
}

public sealed record CreatedResponse(Guid Id, string? Number = null);
