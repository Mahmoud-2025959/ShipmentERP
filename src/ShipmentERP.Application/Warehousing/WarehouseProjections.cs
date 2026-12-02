using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Application.Warehousing;

/// <summary>Builds warehouse read models with their utilisation computed by the database (one aggregate query).</summary>
internal static class WarehouseProjections
{
    private const int UtilizationDecimals = 4;

    private sealed record Usage(Guid WarehouseId, decimal UsedCbm, int ItemCount);

    public static async Task<IReadOnlyList<WarehouseDto>> ToWarehouseDtosAsync(
        this IApplicationDbContext db, IQueryable<Warehouse> warehouses, CancellationToken ct)
    {
        var list = await warehouses.AsNoTracking().OrderBy(w => w.Code).ToListAsync(ct);
        var ids = list.Select(w => w.Id).ToArray();

        var usage = await db.InventoryItems.AsNoTracking()
            .Where(i => ids.Contains(i.WarehouseId) && i.QuantityOnHand > decimal.Zero)
            .GroupBy(i => i.WarehouseId)
            .Select(g => new Usage(g.Key, g.Sum(i => i.QuantityOnHand * i.VolumePerUnitCbm), g.Count()))
            .ToDictionaryAsync(u => u.WarehouseId, ct);

        return list.Select(w => ToDto(w, usage.GetValueOrDefault(w.Id))).ToList();
    }

    private static WarehouseDto ToDto(Warehouse w, Usage? usage)
    {
        var used = usage?.UsedCbm ?? decimal.Zero;
        return new WarehouseDto(
            w.Id, w.Code, w.Name, new AddressDto(w.Address.Line1, w.Address.City, w.Address.Country, w.Address.PostalCode),
            w.CapacityCbm, used, w.FreeCapacity(used), Math.Round(w.Utilization(used), UtilizationDecimals),
            usage?.ItemCount ?? default, w.ProviderVendorId, w.IsActive);
    }

    public static IQueryable<InventoryItemDto> ProjectInventoryItems(this IApplicationDbContext db, IQueryable<InventoryItem> items) =>
        from i in items.AsNoTracking()
        join w in db.Warehouses on i.WarehouseId equals w.Id
        join c in db.Customers on i.CustomerId equals c.Id
        orderby w.Code, c.Name, i.Sku
        select new InventoryItemDto(
            i.Id, w.Id, w.Code, c.Id, c.Name, i.Sku, i.Description,
            i.QuantityOnHand, i.VolumePerUnitCbm, i.QuantityOnHand * i.VolumePerUnitCbm);
}
