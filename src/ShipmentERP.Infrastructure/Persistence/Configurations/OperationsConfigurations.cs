using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.Vendors;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> b)
    {
        b.ToTable(Tables.Shipments, Schemas.Operations, t =>
        {
            t.HasCheckConstraint(ConstraintNames.ShipmentsDates, Sql.GreaterOrEqual(
                Sql.Column(nameof(Shipment.PlannedDeliveryDate)), Sql.Column(nameof(Shipment.PlannedPickupDate))));
            t.HasCheckConstraint(ConstraintNames.ShipmentsDelivered, Sql.Or(
                Sql.NotEqual(Sql.Column(nameof(Shipment.Status)), Sql.EnumValue(ShipmentStatus.Delivered)),
                Sql.IsNotNull(Sql.Column(nameof(Shipment.DeliveredAtUtc)))));
        });

        b.Property(x => x.Number).HasMaxLength(ShipmentFields.Number.MaxLength).IsRequired();
        b.Property(x => x.DelayReason).HasMaxLength(ShipmentFields.DelayReason.MaxLength);
        b.Property(x => x.ReceivedByName).HasMaxLength(ShipmentFields.ReceivedByName.MaxLength);
        b.Property(x => x.ProofOfDeliveryReference).HasMaxLength(ShipmentFields.ProofOfDeliveryReference.MaxLength);
        b.Property(x => x.CancellationReason).HasMaxLength(ShipmentFields.CancellationReason.MaxLength);
        b.OwnsAddress(x => x.Origin, ColumnPrefixes.Origin);
        b.OwnsAddress(x => x.Destination, ColumnPrefixes.Destination);
        b.OwnsCargo(x => x.Cargo);
        b.Ignore(x => x.ActiveAssignment);
        b.Ignore(x => x.IsLate);

        b.HasIndex(x => x.Number).IsUnique();
        b.HasIndex(x => x.SalesOrderId);
        b.HasIndex(x => new { x.Status, x.PlannedDeliveryDate });   // operations board / delayed shipments
        b.HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });       // customer history / revenue by customer

        b.HasOne<SalesOrder>().WithMany().HasForeignKey(x => x.SalesOrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.OriginWarehouseId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.TrackingEvents).WithOne().HasForeignKey(t => t.ShipmentId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.TrackingEvents).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasMany(x => x.Assignments).WithOne().HasForeignKey(a => a.ShipmentId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Assignments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ShipmentTrackingConfiguration : IEntityTypeConfiguration<ShipmentTracking>
{
    public void Configure(EntityTypeBuilder<ShipmentTracking> b)
    {
        b.ToTable(Tables.ShipmentTracking, Schemas.Operations);
        b.Property(x => x.Location).HasMaxLength(ShipmentTrackingFields.Location.MaxLength);
        b.Property(x => x.Note).HasMaxLength(ShipmentTrackingFields.Note.MaxLength);
        b.HasIndex(x => new { x.ShipmentId, x.OccurredAtUtc });
    }
}

internal sealed class ShipmentAssignmentConfiguration : IEntityTypeConfiguration<ShipmentAssignment>
{
    public void Configure(EntityTypeBuilder<ShipmentAssignment> b)
    {
        b.ToTable(Tables.ShipmentAssignments, Schemas.Operations);
        b.Property(x => x.VehiclePlate).HasMaxLength(ShipmentAssignmentFields.VehiclePlate.MaxLength);

        // Only one active assignment per shipment.
        b.HasIndex(x => x.ShipmentId, ConstraintNames.ShipmentAssignmentsActive)
            .IsUnique()
            .HasFilter(Sql.Equal(Sql.Column(nameof(ShipmentAssignment.IsActive)), Sql.True));
        b.HasIndex(x => new { x.CarrierVendorId, x.AssignedAtUtc });

        b.HasOne<Driver>().WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.CarrierVendorId).OnDelete(DeleteBehavior.Restrict);
    }
}
