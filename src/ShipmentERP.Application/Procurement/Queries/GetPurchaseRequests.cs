using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Application.Procurement;

public sealed record GetPurchaseRequestsQuery(Guid? ShipmentId, PurchaseRequestStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<PurchaseRequestListItemDto>>;

internal sealed class GetPurchaseRequestsHandler : IRequestHandler<GetPurchaseRequestsQuery, PagedResult<PurchaseRequestListItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetPurchaseRequestsHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<PurchaseRequestListItemDto>> Handle(GetPurchaseRequestsQuery request, CancellationToken ct)
    {
        var requests = _db.PurchaseRequests.AsNoTracking();
        if (request.ShipmentId.HasValue) requests = requests.Where(r => r.ShipmentId == request.ShipmentId);
        if (request.Status.HasValue) requests = requests.Where(r => r.Status == request.Status);

        return (from r in requests
                join s in _db.Shipments on r.ShipmentId equals s.Id
                orderby r.CreatedAtUtc descending
                select new PurchaseRequestListItemDto(r.Id, r.Number, r.ShipmentId, s.Number, r.Status, r.Quotations.Count, r.CreatedAtUtc))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
