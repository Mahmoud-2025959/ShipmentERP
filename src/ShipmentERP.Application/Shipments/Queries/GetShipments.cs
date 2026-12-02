using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Shipments;

public sealed record GetShipmentsQuery(
    ShipmentStatus? Status, Guid? CustomerId, Guid? CarrierVendorId, string? Search, bool? DelayedOnly,
    int Page = 1, int PageSize = 20) : IRequest<PagedResult<ShipmentListItemDto>>;

internal sealed class GetShipmentsHandler : IRequestHandler<GetShipmentsQuery, PagedResult<ShipmentListItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetShipmentsHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<ShipmentListItemDto>> Handle(GetShipmentsQuery request, CancellationToken ct)
    {
        var shipments = _db.Shipments.AsNoTracking();
        if (request.Status.HasValue) shipments = shipments.Where(s => s.Status == request.Status);
        if (request.CustomerId.HasValue) shipments = shipments.Where(s => s.CustomerId == request.CustomerId);
        if (request.DelayedOnly == true) shipments = shipments.Where(s => s.Status == ShipmentStatus.Delayed);
        if (request.CarrierVendorId.HasValue)
            shipments = shipments.Where(s => s.Assignments.Any(a => a.IsActive && a.CarrierVendorId == request.CarrierVendorId));
        if (!string.IsNullOrWhiteSpace(request.Search))
            shipments = shipments.Where(s => s.Number.Contains(request.Search) || s.Destination.City.Contains(request.Search));

        return (from s in shipments
                join o in _db.SalesOrders on s.SalesOrderId equals o.Id
                join c in _db.Customers on s.CustomerId equals c.Id
                let carrierId = s.Assignments.Where(a => a.IsActive).Select(a => a.CarrierVendorId).FirstOrDefault()
                orderby s.CreatedAtUtc descending
                select new ShipmentListItemDto(
                    s.Id, s.Number, o.Number, s.CustomerId, c.Name, s.Origin.City, s.Destination.City, s.Status,
                    s.PlannedPickupDate, s.PlannedDeliveryDate, s.DeliveredAtUtc, s.RequiresExternalCarrier,
                    _db.Vendors.Where(v => v.Id == carrierId).Select(v => v.Name).FirstOrDefault()))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
