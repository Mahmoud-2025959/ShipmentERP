using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Procurement;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Vendors;

/// <summary>Prices a route from each carrier's contract that is effective on the pick-up date and covers the route.</summary>
internal sealed class CarrierContractRates : ICarrierContractRates
{
    private readonly IApplicationDbContext _db;

    public CarrierContractRates(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ContractQuote>> QuoteAsync(
        IReadOnlyCollection<Guid> carrierIds, string originCity, string destinationCity, decimal weightKg, DateOnly onDate, CancellationToken ct)
    {
        var contracts = await _db.VendorContracts.AsNoTracking().Include(c => c.Rates)
            .Where(c => carrierIds.Contains(c.VendorId) && c.Status == ContractStatus.Active && c.StartDate <= onDate && c.EndDate >= onDate)
            .ToListAsync(ct);

        return contracts
            .Where(c => c.IsEffectiveOn(onDate))
            .Select(c => (Contract: c, Rate: c.RateFor(originCity, destinationCity)))
            .Where(x => x.Rate is not null)
            .GroupBy(x => x.Contract.VendorId)
            .Select(g => g.OrderBy(x => x.Rate!.PriceFor(weightKg)).First())
            .Select(x => new ContractQuote(
                x.Contract.VendorId, x.Contract.Number, x.Rate!.PriceFor(weightKg), x.Contract.Currency, x.Rate.TransitDays, x.Contract.EndDate))
            .ToList();
    }
}
