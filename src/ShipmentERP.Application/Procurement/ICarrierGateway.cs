namespace ShipmentERP.Application.Procurement;

public sealed record CarrierRateRequest(
    string OriginCity, string DestinationCity, decimal WeightKg, decimal VolumeCbm, DateOnly PickupDate, string Currency);

public sealed record CarrierAccount(Guid VendorId, string VendorCode);

public sealed record CarrierRate(Guid VendorId, decimal Amount, string Currency, int TransitDays, DateOnly ValidUntil, string Reference);

/// <summary>
/// Port for external carrier rate APIs. Procurement asks for prices without knowing which provider answers;
/// adding a real carrier means adding an adapter in Infrastructure, not changing any workflow (ERP-15).
/// </summary>
public interface ICarrierGateway
{
    Task<IReadOnlyList<CarrierRate>> GetRatesAsync(
        CarrierRateRequest request, IReadOnlyCollection<CarrierAccount> carriers, CancellationToken cancellationToken);
}
