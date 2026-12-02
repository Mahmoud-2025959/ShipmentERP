using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Reporting;

/// <summary>Carriers: shipments handled, on-time performance, current delays, costs and quality evaluations.</summary>
public sealed record GetVendorDashboardQuery(DashboardFilter Filter) : IRequest<VendorDashboardDto>;

internal sealed class GetVendorDashboardValidator : AbstractValidator<GetVendorDashboardQuery>
{
    public GetVendorDashboardValidator() => RuleFor(x => x.Filter).NotNull().SetValidator(new DashboardFilterValidator());
}

internal sealed class GetVendorDashboardHandler : IRequestHandler<GetVendorDashboardQuery, VendorDashboardDto>
{
    private sealed record VendorAmount(Guid VendorId, decimal Amount);

    private readonly IApplicationDbContext _db;
    private readonly IFinancialSummaryReader _finance;
    private readonly TimeProvider _timeProvider;

    public GetVendorDashboardHandler(IApplicationDbContext db, IFinancialSummaryReader finance, TimeProvider timeProvider)
    {
        _db = db;
        _finance = finance;
        _timeProvider = timeProvider;
    }

    public async Task<VendorDashboardDto> Handle(GetVendorDashboardQuery request, CancellationToken ct)
    {
        var filter = request.Filter;
        var today = _timeProvider.UtcToday();
        var shipments = _db.ReportShipments(filter);

        var carriers = _db.Vendors.AsNoTracking().Where(v => v.Type == VendorType.Carrier);
        if (filter.VendorId.HasValue) carriers = carriers.Where(v => v.Id == filter.VendorId);
        var vendors = await carriers.OrderBy(v => v.Code).Select(v => new { v.Id, v.Code, v.Name }).ToListAsync(ct);

        var handled = await shipments
            .Select(s => s.Assignments.Where(a => a.IsActive).Select(a => a.CarrierVendorId).FirstOrDefault())
            .ToListAsync(ct);
        var delayed = await shipments
            .Where(ShipmentMetrics.DelayedOn(today))
            .Select(s => s.Assignments.Where(a => a.IsActive).Select(a => a.CarrierVendorId).FirstOrDefault())
            .ToListAsync(ct);
        var deliveries = await shipments.LoadDeliveriesAsync(ct);

        var confirmed = await _db.ReportVendorCosts(filter)
            .GroupBy(i => i.VendorId).Select(g => new VendorAmount(g.Key, g.Sum(i => i.Total))).ToListAsync(ct);
        var accrued = await _db.ReportAccruedOrders(filter)
            .GroupBy(o => o.VendorId).Select(g => new VendorAmount(g.Key, g.Sum(o => o.Amount))).ToListAsync(ct);

        var evaluations = _db.VendorEvaluations.AsNoTracking();
        if (filter.From.HasValue) evaluations = evaluations.Where(e => e.EvaluatedOn >= filter.From);
        if (filter.To.HasValue) evaluations = evaluations.Where(e => e.EvaluatedOn <= filter.To);
        var quality = await evaluations
            .GroupBy(e => e.VendorId)
            .Select(g => new
            {
                VendorId = g.Key,
                Count = g.Count(),
                OnTime = g.Average(e => (decimal)e.OnTimeScore),
                Quality = g.Average(e => (decimal)e.QualityScore),
                Communication = g.Average(e => (decimal)e.CommunicationScore)
            })
            .ToDictionaryAsync(q => q.VendorId, ct);

        var rows = vendors.Select(v =>
        {
            var vendorDeliveries = deliveries.Where(d => d.CarrierVendorId == v.Id).ToList();
            var performance = vendorDeliveries.Summarize();
            var score = quality.GetValueOrDefault(v.Id);

            return new VendorPerformanceDto(
                v.Id, v.Code, v.Name,
                handled.Count(id => id == v.Id),
                performance.Delivered,
                performance.Late,
                performance.OnTimeRate,
                delayed.Count(id => id == v.Id),
                confirmed.Where(c => c.VendorId == v.Id).Sum(c => c.Amount),
                accrued.Where(a => a.VendorId == v.Id).Sum(a => a.Amount),
                score is null ? null : VendorEvaluation.CombineScores(score.OnTime, score.Quality, score.Communication),
                score?.Count ?? default);
        }).ToList();

        return new VendorDashboardDto(_timeProvider.UtcNow(), await _finance.BaseCurrencyAsync(ct), rows);
    }
}
