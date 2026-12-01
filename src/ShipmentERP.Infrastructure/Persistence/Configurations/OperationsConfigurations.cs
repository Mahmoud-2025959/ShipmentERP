using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> b)
    {
        b.ToTable("Shipments", Schemas.Operations, t =>
        {
            t.HasCheckConstraint("CK_Shipments_Dates", "[PlannedDeliveryDate] >= [PlannedPickupDate]");
            t.HasCheckConstraint("CK_Shipments_Delivered", "[Status] <> 8 OR [DeliveredAtUtc] IS NOT NULL");
        });
        b.Property(x => x.Number).HasMaxLength(30).IsRequired();
        b.Property(x => x.DelayReason).HasMaxLength(500);
        b.Property(x => x.ReceivedByName).HasMaxLength(150);
        b.Property(x => x.ProofOfDeliveryReference).HasMaxLength(200);
        b.Property(x => x.CancellationReason).HasMaxLength(500);
        b.OwnsAddress(x => x.Origin, "Origin");
        b.OwnsAddress(x => x.Destination, "Destination");
        b.OwnsCargo(x => x.Cargo);
        b.Ignore(x => x.ActiveAssignment);
        b.Ignore(x => x.IsLate);

        b.HasIndex(x => x.Number).IsUnique();
        b.HasIndex(x => x.SalesOrderId);
        b.HasIndex(x => new { x.Status, x.PlannedDeliveryDate });   // operations board / delayed shipments
        b.HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });       // customer history / revenue by customer

        b.HasOne<SalesOrder>().WithMany().HasForeignKey(x => x.SalesOrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);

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
        b.ToTable("ShipmentTracking", Schemas.Operations);
        b.Property(x => x.Location).HasMaxLength(200);
        b.Property(x => x.Note).HasMaxLength(1000);
        b.HasIndex(x => new { x.ShipmentId, x.OccurredAtUtc });
    }
}

internal sealed class ShipmentAssignmentConfiguration : IEntityTypeConfiguration<ShipmentAssignment>
{
    public void Configure(EntityTypeBuilder<ShipmentAssignment> b)
    {
        b.ToTable("ShipmentAssignments", Schemas.Operations);
        b.Property(x => x.VehiclePlate).HasMaxLength(20);
        // Only one active assignment per shipment.
        b.HasIndex(x => x.ShipmentId, "UX_ShipmentAssignments_Active").IsUnique().HasFilter("[IsActive] = 1");
        b.HasIndex(x => new { x.CarrierVendorId, x.AssignedAtUtc });
        b.HasOne<Driver>().WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.CarrierVendorId).OnDelete(DeleteBehavior.Restrict);
    }
}
