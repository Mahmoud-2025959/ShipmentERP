using MediatR;
using ShipmentERP.Application.Common.Interfaces;

namespace ShipmentERP.Application.Warehousing;

/// <summary>All warehouses with capacity, used and free space and utilisation (warehouse utilisation KPI).</summary>
public sealed record GetWarehousesQuery(bool? IsActive) : IRequest<IReadOnlyList<WarehouseDto>>;

internal sealed class GetWarehousesHandler : IRequestHandler<GetWarehousesQuery, IReadOnlyList<WarehouseDto>>
{
    private readonly IApplicationDbContext _db;

    public GetWarehousesHandler(IApplicationDbContext db) => _db = db;

    public Task<IReadOnlyList<WarehouseDto>> Handle(GetWarehousesQuery request, CancellationToken ct)
    {
        var warehouses = _db.Warehouses.AsQueryable();
        if (request.IsActive.HasValue) warehouses = warehouses.Where(w => w.IsActive == request.IsActive);
        return _db.ToWarehouseDtosAsync(warehouses, ct);
    }
}
