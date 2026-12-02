using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Shipments;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Application.Warehousing;

/// <summary>Loads an inventory item for a stock change, and saves it. Movement history is not loaded: new movements are appended.</summary>
public interface IInventoryItemRepository
{
    Task<InventoryItem> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>How much of a warehouse's capacity is in use (m³ of goods on hand).</summary>
public interface IWarehouseCapacity
{
    Task<decimal> UsedVolumeAsync(Guid warehouseId, CancellationToken cancellationToken);
}

internal sealed class InventoryItemRepository : IInventoryItemRepository
{
    private readonly IApplicationDbContext _db;

    public InventoryItemRepository(IApplicationDbContext db) => _db = db;

    public async Task<InventoryItem> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.InventoryItems.FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
        ?? throw NotFoundException.For<InventoryItem>(id);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => _db.SaveChangesAsync(cancellationToken);
}

internal sealed class WarehouseCapacity : IWarehouseCapacity
{
    private readonly IApplicationDbContext _db;

    public WarehouseCapacity(IApplicationDbContext db) => _db = db;

    public async Task<decimal> UsedVolumeAsync(Guid warehouseId, CancellationToken cancellationToken) =>
        await _db.InventoryItems
            .Where(i => i.WarehouseId == warehouseId)
            .SumAsync(i => (decimal?)(i.QuantityOnHand * i.VolumePerUnitCbm), cancellationToken) ?? decimal.Zero;
}

internal sealed class WarehouseDirectory : IWarehouseDirectory
{
    private readonly IApplicationDbContext _db;

    public WarehouseDirectory(IApplicationDbContext db) => _db = db;

    public Task<bool> IsActiveAsync(Guid warehouseId, CancellationToken cancellationToken) =>
        _db.Warehouses.AnyAsync(w => w.Id == warehouseId && w.IsActive, cancellationToken);
}
