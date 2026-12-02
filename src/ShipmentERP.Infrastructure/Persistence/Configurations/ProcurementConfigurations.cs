using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequest>
{
    public void Configure(EntityTypeBuilder<PurchaseRequest> b)
    {
        b.ToTable(Tables.PurchaseRequests, Schemas.Procurement);
        b.Property(x => x.Number).HasMaxLength(PurchaseRequestFields.Number.MaxLength).IsRequired();
        b.Property(x => x.Reason).HasMaxLength(PurchaseRequestFields.Reason.MaxLength).IsRequired();
        b.Property(x => x.CancellationReason).HasMaxLength(PurchaseRequestFields.CancellationReason.MaxLength);
        b.Ignore(x => x.SelectedQuotation);

        b.HasIndex(x => x.Number).IsUnique();
        b.HasIndex(x => x.Status);

        // A shipment has at most one purchase request in progress.
        b.HasIndex(x => x.ShipmentId, ConstraintNames.PurchaseRequestsActivePerShipment)
            .IsUnique()
            .HasFilter(Sql.In(Sql.Column(nameof(PurchaseRequest.Status)),
                Sql.EnumValue(PurchaseRequestStatus.Open), Sql.EnumValue(PurchaseRequestStatus.Quoted), Sql.EnumValue(PurchaseRequestStatus.Ordered)));

        b.HasOne<Shipment>().WithMany().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Quotations).WithOne().HasForeignKey(q => q.PurchaseRequestId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Quotations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class VendorQuotationConfiguration : IEntityTypeConfiguration<VendorQuotation>
{
    public void Configure(EntityTypeBuilder<VendorQuotation> b)
    {
        b.ToTable(Tables.VendorQuotations, Schemas.Procurement, t =>
        {
            t.HasCheckConstraint(ConstraintNames.VendorQuotationsAmount,
                Sql.GreaterThan(Sql.Column(nameof(VendorQuotation.Amount)), Sql.Value(decimal.Zero)));
            t.HasCheckConstraint(ConstraintNames.VendorQuotationsTransitDays,
                Sql.GreaterThan(Sql.Column(nameof(VendorQuotation.TransitDays)), Sql.Value(default(int))));
        });

        b.Property(x => x.Currency).HasMaxLength(VendorQuotationFields.Currency.MaxLength).IsFixedLength().IsRequired();
        b.Property(x => x.Notes).HasMaxLength(VendorQuotationFields.Notes.MaxLength);

        // One quotation per vendor per request, and at most one selected quotation per request.
        b.HasIndex(x => new { x.PurchaseRequestId, x.VendorId }).IsUnique();
        b.HasIndex(x => x.PurchaseRequestId, ConstraintNames.VendorQuotationsSelected)
            .IsUnique()
            .HasFilter(Sql.Equal(Sql.Column(nameof(VendorQuotation.IsSelected)), Sql.True));

        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> b)
    {
        b.ToTable(Tables.PurchaseOrders, Schemas.Procurement, t =>
            t.HasCheckConstraint(ConstraintNames.PurchaseOrdersAmount,
                Sql.GreaterThan(Sql.Column(nameof(PurchaseOrder.Amount)), Sql.Value(decimal.Zero))));

        b.Property(x => x.Number).HasMaxLength(PurchaseOrderFields.Number.MaxLength).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(PurchaseOrderFields.Currency.MaxLength).IsFixedLength().IsRequired();
        b.Property(x => x.RejectionReason).HasMaxLength(PurchaseOrderFields.RejectionReason.MaxLength);
        b.Property(x => x.CancellationReason).HasMaxLength(PurchaseOrderFields.CancellationReason.MaxLength);
        b.Ignore(x => x.IsActive);

        b.HasIndex(x => x.Number).IsUnique();
        b.HasIndex(x => new { x.ShipmentId, x.VendorId, x.Status });   // "approved PO for this carrier on this shipment?"
        b.HasIndex(x => new { x.VendorId, x.CreatedAtUtc });           // vendor costs / vendor dashboard

        // A purchase request leads to at most one order in progress (draft, pending or approved).
        b.HasIndex(x => x.PurchaseRequestId, ConstraintNames.PurchaseOrdersActivePerRequest)
            .IsUnique()
            .HasFilter(Sql.In(Sql.Column(nameof(PurchaseOrder.Status)),
                PurchaseOrder.ActiveStatuses.Select(s => Sql.EnumValue(s)).ToArray()));

        b.HasOne<PurchaseRequest>().WithMany().HasForeignKey(x => x.PurchaseRequestId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<VendorQuotation>().WithMany().HasForeignKey(x => x.VendorQuotationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Shipment>().WithMany().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
    }
}
