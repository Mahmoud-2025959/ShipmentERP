using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Warehousing;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Reporting;

/// <summary>Operations: shipments by status, delivery times, delays by carrier, volume by destination, warehouse utilisation.</summary>
public sealed record GetOperationsDashboardQuery(DashboardFilter Filter) : IRequest<OperationsDashboardDto>;

internal sealed class GetOperationsDashboardValidator : AbstractValidator<GetOperationsDashboardQuery>
{
    public GetOperationsDashboardValidator() => RuleFor(x => x.Filter).NotNull().SetValidator(new DashboardFilterValidator());
}

internal sealed class GetOperationsDashboardHandler : IRequestHandler<GetOperationsDashboardQuery, OperationsDashboardDto>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public GetOperationsDashboardHandler(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<OperationsDashboardDto> Handle(GetOperationsDashboardQuery request, CancellationToken ct)
    {
        var shipments = _db.ReportShipments(request.Filter);
        var today = _timeProvider.UtcToday();

        var byStatus = await shipments
            .GroupBy(s => s.Status)
            .Select(g => new ShipmentStatusCountDto(g.Key, g.Count()))
            .ToListAsync(ct);

        var deliveries = await shipments.LoadDeliveriesAsync(ct);

        return new OperationsDashboardDto(
            _timeProvider.UtcNow(),
            byStatus.OrderBy(s => s.Status).ToList(),
            deliveries.Summarize(),
            await DelaysByCarrierAsync(shipments, deliveries, today, ct),
            await VolumeByDestinationAsync(shipments, ct),
            await _db.ToWarehouseDtosAsync(_db.Warehouses.Where(w => w.IsActive), ct));
    }

    private async Task<IReadOnlyList<CarrierDelayDto>> DelaysByCarrierAsync(
        IQueryable<Shipment> shipments, IReadOnlyCollection<DeliveryRecord> deliveries, DateOnly today, CancellationToken ct)
    {
        var delayedNow = await shipments
            .Where(ShipmentMetrics.DelayedOn(today))
            .Select(s => s.Assignments.Where(a => a.IsActive).Select(a => a.CarrierVendorId).FirstOrDefault())
            .ToListAsync(ct);
        var lateDeliveries = deliveries.Where(d => d.IsLate).Select(d => d.CarrierVendorId).ToList();

        var carriers = delayedNow.Concat(lateDeliveries).Distinct().ToList();
        var nameOf = await _db.CarrierNameResolverAsync(carriers, ct);

        return carriers
            .Select(id => new CarrierDelayDto(id, nameOf(id), delayedNow.Count(c => c == id), lateDeliveries.Count(c => c == id)))
            .OrderByDescending(c => c.DelayedNow + c.LateDeliveries)
            .ToList();
    }

    private static async Task<IReadOnlyList<DestinationVolumeDto>> VolumeByDestinationAsync(IQueryable<Shipment> shipments, CancellationToken ct) =>
        await shipments
            .GroupBy(s => new { s.Destination.City, s.Destination.Country })
            .OrderByDescending(g => g.Count())
            .Take(ReportingDefaults.TopCount)
            .Select(g => new DestinationVolumeDto(
                g.Key.City, g.Key.Country, g.Count(), g.Sum(s => s.Cargo.WeightKg), g.Sum(s => s.Cargo.VolumeCbm)))
            .ToListAsync(ct);
}
