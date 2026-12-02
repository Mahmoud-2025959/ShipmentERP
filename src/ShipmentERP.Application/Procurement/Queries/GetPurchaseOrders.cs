using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Application.Procurement;

public sealed record GetPurchaseOrdersQuery(Guid? VendorId, Guid? ShipmentId, PurchaseOrderStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<PurchaseOrderDto>>;

internal sealed class GetPurchaseOrdersHandler : IRequestHandler<GetPurchaseOrdersQuery, PagedResult<PurchaseOrderDto>>
{
    private readonly IApplicationDbContext _db;

    public GetPurchaseOrdersHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<PurchaseOrderDto>> Handle(GetPurchaseOrdersQuery request, CancellationToken ct)
    {
        var orders = _db.PurchaseOrders.AsNoTracking();
        if (request.VendorId.HasValue) orders = orders.Where(o => o.VendorId == request.VendorId);
        if (request.ShipmentId.HasValue) orders = orders.Where(o => o.ShipmentId == request.ShipmentId);
        if (request.Status.HasValue) orders = orders.Where(o => o.Status == request.Status);

        return _db.ProjectPurchaseOrders(orders).ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
