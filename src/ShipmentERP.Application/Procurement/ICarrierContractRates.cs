namespace ShipmentERP.Application.Procurement;

/// <summary>A price taken from a carrier's effective framework contract instead of the open market.</summary>
public sealed record ContractQuote(Guid VendorId, string ContractNumber, decimal Amount, string Currency, int TransitDays, DateOnly ValidUntil);

/// <summary>Owned by Procurement, implemented by Vendor Management: agreed contract prices for a route.</summary>
public interface ICarrierContractRates
{
    Task<IReadOnlyList<ContractQuote>> QuoteAsync(
        IReadOnlyCollection<Guid> carrierIds, string originCity, string destinationCity, decimal weightKg, DateOnly onDate,
        CancellationToken cancellationToken);
}
