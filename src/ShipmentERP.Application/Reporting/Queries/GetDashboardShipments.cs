using FluentValidation;
using MediatR;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Reporting;

/// <summary>The dashboard figure a drill-down opens.</summary>
public enum ShipmentMetric
{
    /// <summary>All shipments except cancelled ones (the "total shipments" figure).</summary>
    All = 1,
    InProgress = 2,
    Delivered = 3,
    Delayed = 4,
    Cancelled = 5
}

/// <summary>
/// Drill-down: the shipments behind a dashboard figure, with the same filter, so the list always adds up to the number
/// that was clicked. Each row carries its invoiced revenue and confirmed carrier cost.
/// </summary>
public sealed record GetDashboardShipmentsQuery(DashboardFilter Filter, ShipmentMetric Metric, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<DashboardShipmentDto>>;

internal sealed class GetDashboardShipmentsValidator : AbstractValidator<GetDashboardShipmentsQuery>
{
    public GetDashboardShipmentsValidator()
    {
        RuleFor(x => x.Filter).NotNull().SetValidator(new DashboardFilterValidator());
        RuleFor(x => x.Metric).IsInEnum();
    }
}

internal sealed class GetDashboardShipmentsHandler : IRequestHandler<GetDashboardShipmentsQuery, PagedResult<DashboardShipmentDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public GetDashboardShipmentsHandler(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public Task<PagedResult<DashboardShipmentDto>> Handle(GetDashboardShipmentsQuery request, CancellationToken ct)
    {
        var shipments = _db.ReportShipments(request.Filter);
        shipments = request.Metric switch
        {
            ShipmentMetric.InProgress => shipments.Where(s => ShipmentMetrics.InProgressStatuses.Contains(s.Status)),
            ShipmentMetric.Delivered => shipments.Where(s => s.Status == ShipmentStatus.Delivered),
            ShipmentMetric.Delayed => shipments.Where(ShipmentMetrics.DelayedOn(_timeProvider.UtcToday())),
            ShipmentMetric.Cancelled => shipments.Where(s => s.Status == ShipmentStatus.Cancelled),
            _ => shipments.Where(s => s.Status != ShipmentStatus.Cancelled)
        };

        var rows =
            from s in shipments
            join c in _db.Customers on s.CustomerId equals c.Id
            let carrierId = s.Assignments.Where(a => a.IsActive).Select(a => a.CarrierVendorId).FirstOrDefault()
            orderby s.PlannedPickupDate descending, s.Number descending
            select new DashboardShipmentDto(
                s.Id, s.Number, c.Id, c.Name, s.Origin.City, s.Destination.City, s.Status,
                s.PlannedPickupDate, s.PlannedDeliveryDate, s.DeliveredAtUtc, carrierId,
                _db.Vendors.Where(v => v.Id == carrierId).Select(v => v.Name).FirstOrDefault(),
                _db.CustomerInvoices
                    .Where(i => i.ShipmentId == s.Id && CustomerInvoice.ActiveStatuses.Contains(i.Status))
                    .Sum(i => (decimal?)i.Subtotal) ?? decimal.Zero,
                _db.VendorInvoices
                    .Where(i => i.ShipmentId == s.Id && VendorInvoice.ConfirmedCostStatuses.Contains(i.Status))
                    .Sum(i => (decimal?)i.Total) ?? decimal.Zero);

        return rows.ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
