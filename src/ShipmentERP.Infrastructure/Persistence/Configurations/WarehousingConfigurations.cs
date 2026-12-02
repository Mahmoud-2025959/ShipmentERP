using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.Vendors;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> b)
    {
        b.ToTable(Tables.Warehouses, Schemas.Warehouse, t =>
            t.HasCheckConstraint(ConstraintNames.WarehousesCapacity,
                Sql.GreaterThan(Sql.Column(nameof(Warehouse.CapacityCbm)), Sql.Value(decimal.Zero))));

        b.Property(x => x.Code).HasMaxLength(WarehouseFields.Code.MaxLength).IsRequired();
        b.Property(x => x.Name).HasMaxLength(WarehouseFields.Name.MaxLength).IsRequired();
        b.Property(x => x.CapacityCbm).HasPrecision(ColumnTypes.MeasurePrecision, ColumnTypes.MeasureScale);
        b.OwnsAddress(x => x.Address, ColumnPrefixes.None);

        b.HasIndex(x => x.Code).IsUnique();
        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.ProviderVendorId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    /// <summary>Shadow row version: concurrent stock changes of the same item cannot overwrite each other.</summary>
    private const string RowVersion = nameof(RowVersion);

    public void Configure(EntityTypeBuilder<InventoryItem> b)
    {
        b.ToTable(Tables.InventoryItems, Schemas.Warehouse, t =>
        {
            // Stock is only changed through movements and can never be negative.
            t.HasCheckConstraint(ConstraintNames.InventoryItemsQuantity,
                Sql.GreaterOrEqual(Sql.Column(nameof(InventoryItem.QuantityOnHand)), Sql.Value(decimal.Zero)));
            t.HasCheckConstraint(ConstraintNames.InventoryItemsVolume,
                Sql.GreaterOrEqual(Sql.Column(nameof(InventoryItem.VolumePerUnitCbm)), Sql.Value(decimal.Zero)));
        });

        b.Property(x => x.Sku).HasMaxLength(InventoryItemFields.Sku.MaxLength).IsRequired();
        b.Property(x => x.Description).HasMaxLength(InventoryItemFields.Description.MaxLength).IsRequired();
        b.Property(x => x.QuantityOnHand).HasPrecision(ColumnTypes.MeasurePrecision, ColumnTypes.MeasureScale);
        b.Property(x => x.VolumePerUnitCbm).HasPrecision(ColumnTypes.MeasurePrecision, ColumnTypes.MeasureScale);
        b.Ignore(x => x.VolumeOnHandCbm);
        b.Property<byte[]>(RowVersion).IsRowVersion();

        // One stock line per customer and SKU in a warehouse.
        b.HasIndex(x => new { x.WarehouseId, x.CustomerId, x.Sku }).IsUnique();
        b.HasIndex(x => x.CustomerId);

        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Movements).WithOne().HasForeignKey(m => m.InventoryItemId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Movements).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> b)
    {
        b.ToTable(Tables.InventoryMovements, Schemas.Warehouse, t =>
            t.HasCheckConstraint(ConstraintNames.InventoryMovementsQuantity,
                Sql.NotEqual(Sql.Column(nameof(InventoryMovement.QuantityChange)), Sql.Value(decimal.Zero))));

        b.Property(x => x.QuantityChange).HasPrecision(ColumnTypes.MeasurePrecision, ColumnTypes.MeasureScale);
        b.Property(x => x.Reference).HasMaxLength(InventoryMovementFields.Reference.MaxLength);
        b.Property(x => x.Reason).HasMaxLength(InventoryMovementFields.Reason.MaxLength);

        b.HasIndex(x => new { x.InventoryItemId, x.OccurredAtUtc });
        b.HasIndex(x => x.ShipmentId);
        b.HasIndex(x => new { x.Type, x.OccurredAtUtc });   // damage/loss reports

        b.HasOne<Shipment>().WithMany().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
