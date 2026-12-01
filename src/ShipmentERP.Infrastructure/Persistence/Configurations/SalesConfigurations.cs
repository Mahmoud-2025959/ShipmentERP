using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class ShipmentRequestConfiguration : IEntityTypeConfiguration<ShipmentRequest>
{
    public void Configure(EntityTypeBuilder<ShipmentRequest> b)
    {
        b.ToTable("ShipmentRequests", Schemas.Sales);
        b.Property(x => x.Number).HasMaxLength(30).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.OwnsAddress(x => x.Origin, "Origin");
        b.OwnsAddress(x => x.Destination, "Destination");
        b.OwnsCargo(x => x.Cargo);
        b.HasIndex(x => x.Number).IsUnique();
        b.HasIndex(x => new { x.CustomerId, x.Status });
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CustomerContact>().WithMany().HasForeignKey(x => x.CustomerContactId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class QuotationConfiguration : IEntityTypeConfiguration<Quotation>
{
    public void Configure(EntityTypeBuilder<Quotation> b)
    {
        b.ToTable("Quotations", Schemas.Sales, t =>
        {
            t.HasCheckConstraint("CK_Quotations_TaxRate", "[TaxRate] >= 0 AND [TaxRate] <= 1");
            t.HasCheckConstraint("CK_Quotations_Total", "[Total] = [Subtotal] + [TaxAmount]");
        });
        b.Property(x => x.Number).HasMaxLength(30).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        b.Property(x => x.TaxRate).HasPrecision(5, 4);
        b.Property(x => x.RejectionReason).HasMaxLength(1000);
        b.HasIndex(x => x.Number).IsUnique();
        b.HasIndex(x => new { x.CustomerId, x.Status });
        b.HasIndex(x => x.ShipmentRequestId);
        b.HasOne<ShipmentRequest>().WithMany().HasForeignKey(x => x.ShipmentRequestId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.QuotationId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class QuotationLineConfiguration : IEntityTypeConfiguration<QuotationLine>
{
    public void Configure(EntityTypeBuilder<QuotationLine> b)
    {
        b.ToTable("QuotationLines", Schemas.Sales, t => t.HasCheckConstraint("CK_QuotationLines_Quantity", "[Quantity] > 0"));
        b.Property(x => x.Description).HasMaxLength(300).IsRequired();
        b.Property(x => x.Quantity).HasPrecision(12, 3);
    }
}

internal sealed class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrder>
{
    public void Configure(EntityTypeBuilder<SalesOrder> b)
    {
        b.ToTable("SalesOrders", Schemas.Sales);
        b.Property(x => x.Number).HasMaxLength(30).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        b.Property(x => x.CancellationReason).HasMaxLength(1000);
        b.OwnsAddress(x => x.Origin, "Origin");
        b.OwnsAddress(x => x.Destination, "Destination");
        b.OwnsCargo(x => x.Cargo);
        b.HasIndex(x => x.Number).IsUnique();
        // One order per quotation.
        b.HasIndex(x => x.QuotationId).IsUnique();
        b.HasIndex(x => new { x.CustomerId, x.Status });
        b.HasOne<Quotation>().WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}
