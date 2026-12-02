using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

/// <summary>Column name prefixes for owned value objects (e.g. OriginCity, BillingCity, CargoWeightKg).</summary>
internal static class ColumnPrefixes
{
    public const string None = "";
    public const string Billing = nameof(Billing);
    public const string Origin = nameof(ShipmentRequest.Origin);
    public const string Destination = nameof(ShipmentRequest.Destination);
    public const string Cargo = nameof(Cargo);
}
