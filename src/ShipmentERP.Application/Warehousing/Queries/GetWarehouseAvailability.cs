using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Application.Warehousing;

/// <summary>Step 5: Operations checks what a customer has in stock in a warehouse, and how much space is free.</summary>
public sealed record GetWarehouseAvailabilityQuery(Guid WarehouseId, Guid? CustomerId, bool InStockOnly = true)
    : IRequest<WarehouseAvailabilityDto>;

internal sealed class GetWarehouseAvailabilityHandler : IRequestHandler<GetWarehouseAvailabilityQuery, WarehouseAvailabilityDto>
{
    private readonly IApplicationDbContext _db;

    public GetWarehouseAvailabilityHandler(IApplicationDbContext db) => _db = db;

    public async Task<WarehouseAvailabilityDto> Handle(GetWarehouseAvailabilityQuery request, CancellationToken ct)
    {
        var warehouse = (await _db.ToWarehouseDtosAsync(_db.Warehouses.Where(w => w.Id == request.WarehouseId), ct)).SingleOrDefault()
            ?? throw NotFoundException.For<Warehouse>(request.WarehouseId);

        var items = _db.InventoryItems.Where(i => i.WarehouseId == request.WarehouseId);
        if (request.CustomerId.HasValue) items = items.Where(i => i.CustomerId == request.CustomerId);
        if (request.InStockOnly) items = items.Where(i => i.QuantityOnHand > decimal.Zero);

        return new WarehouseAvailabilityDto(warehouse, await _db.ProjectInventoryItems(items).ToListAsync(ct));
    }
}
