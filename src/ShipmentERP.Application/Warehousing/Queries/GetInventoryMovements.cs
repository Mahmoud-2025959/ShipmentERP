using MediatR;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Warehousing;

/// <summary>Incoming and outgoing goods, damage and loss reports: the stock history behind every quantity on hand.</summary>
public sealed record GetInventoryMovementsQuery(
    Guid? WarehouseId, Guid? InventoryItemId, Guid? ShipmentId, InventoryMovementType? Type, DateTime? FromUtc, DateTime? ToUtc,
    int Page = 1, int PageSize = 20) : IRequest<PagedResult<InventoryMovementDto>>;

internal sealed class GetInventoryMovementsHandler : IRequestHandler<GetInventoryMovementsQuery, PagedResult<InventoryMovementDto>>
{
    private readonly IApplicationDbContext _db;

    public GetInventoryMovementsHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<InventoryMovementDto>> Handle(GetInventoryMovementsQuery request, CancellationToken ct)
    {
        var rows =
            from m in _db.InventoryMovements
            join i in _db.InventoryItems on m.InventoryItemId equals i.Id
            join s in _db.Shipments on m.ShipmentId equals (Guid?)s.Id into shipments
            from s in shipments.DefaultIfEmpty()
            select new { m, i, ShipmentNumber = s == null ? null : s.Number };

        if (request.WarehouseId.HasValue) rows = rows.Where(r => r.i.WarehouseId == request.WarehouseId);
        if (request.InventoryItemId.HasValue) rows = rows.Where(r => r.m.InventoryItemId == request.InventoryItemId);
        if (request.ShipmentId.HasValue) rows = rows.Where(r => r.m.ShipmentId == request.ShipmentId);
        if (request.Type.HasValue) rows = rows.Where(r => r.m.Type == request.Type);
        if (request.FromUtc.HasValue) rows = rows.Where(r => r.m.OccurredAtUtc >= request.FromUtc);
        if (request.ToUtc.HasValue) rows = rows.Where(r => r.m.OccurredAtUtc <= request.ToUtc);

        return rows
            .OrderByDescending(r => r.m.OccurredAtUtc)
            .Select(r => new InventoryMovementDto(
                r.m.Id, r.m.InventoryItemId, r.i.Sku, r.i.WarehouseId, r.m.Type, r.m.QuantityChange,
                r.m.ShipmentId, r.ShipmentNumber, r.m.Reference, r.m.Reason, r.m.OccurredAtUtc))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
