using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Vendors;

public sealed record GetVendorContractsQuery(Guid? VendorId, ContractStatus? Status) : IRequest<IReadOnlyList<VendorContractDto>>;

public sealed record GetVendorContractQuery(Guid ContractId) : IRequest<VendorContractDto>;

internal static class VendorContractProjection
{
    public static async Task<List<VendorContractDto>> ToDtosAsync(
        this IApplicationDbContext db, IQueryable<VendorContract> contracts, DateOnly today, CancellationToken ct)
    {
        var rows = await (
            from c in contracts.AsNoTracking().Include(c => c.Rates)
            join v in db.Vendors on c.VendorId equals v.Id
            orderby v.Name, c.StartDate descending
            select new { c, VendorName = v.Name })
            .ToListAsync(ct);

        // Effectiveness is decided by the domain entity for today's date.
        return rows.Select(r => new VendorContractDto(
            r.c.Id, r.c.Number, r.c.VendorId, r.VendorName, r.c.StartDate, r.c.EndDate, r.c.PaymentTermsDays, r.c.Currency, r.c.Status,
            r.c.IsEffectiveOn(today), r.c.TerminationReason,
            r.c.Rates.OrderBy(x => x.OriginCity).ThenBy(x => x.DestinationCity)
                .Select(x => new VendorServiceRateDto(x.Id, x.OriginCity, x.DestinationCity, x.RatePerKg, x.MinimumCharge, x.TransitDays))
                .ToList())).ToList();
    }
}

internal sealed class GetVendorContractsHandler : IRequestHandler<GetVendorContractsQuery, IReadOnlyList<VendorContractDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public GetVendorContractsHandler(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<VendorContractDto>> Handle(GetVendorContractsQuery request, CancellationToken ct)
    {
        var contracts = _db.VendorContracts.AsQueryable();
        if (request.VendorId.HasValue) contracts = contracts.Where(c => c.VendorId == request.VendorId);
        if (request.Status.HasValue) contracts = contracts.Where(c => c.Status == request.Status);
        return await _db.ToDtosAsync(contracts, _timeProvider.UtcToday(), ct);
    }
}

internal sealed class GetVendorContractHandler : IRequestHandler<GetVendorContractQuery, VendorContractDto>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public GetVendorContractHandler(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<VendorContractDto> Handle(GetVendorContractQuery request, CancellationToken ct) =>
        (await _db.ToDtosAsync(_db.VendorContracts.Where(c => c.Id == request.ContractId), _timeProvider.UtcToday(), ct)).SingleOrDefault()
        ?? throw NotFoundException.For<VendorContract>(request.ContractId);
}
