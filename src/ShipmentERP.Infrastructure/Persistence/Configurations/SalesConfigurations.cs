using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class ShipmentRequestConfiguration : IEntityTypeConfiguration<ShipmentRequest>
{
    public void Configure(EntityTypeBuilder<ShipmentRequest> b)
    {
        b.ToTable(Tables.ShipmentRequests, Schemas.Sales);
        b.Property(x => x.Number).HasMaxLength(ShipmentRequestFields.Number.MaxLength).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(ShipmentRequestFields.Notes.MaxLength);
        b.OwnsAddress(x => x.Origin, ColumnPrefixes.Origin);
        b.OwnsAddress(x => x.Destination, ColumnPrefixes.Destination);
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
        var taxRate = Sql.Column(nameof(Quotation.TaxRate));

        b.ToTable(Tables.Quotations, Schemas.Sales, t =>
        {
            t.HasCheckConstraint(ConstraintNames.QuotationsTaxRate, Sql.And(
                Sql.GreaterOrEqual(taxRate, Sql.Value(Quotation.MinTaxRate)),
                Sql.LessOrEqual(taxRate, Sql.Value(Quotation.MaxTaxRate))));
            t.HasCheckConstraint(ConstraintNames.QuotationsTotal, Sql.Equal(
                Sql.Column(nameof(Quotation.Total)),
                Sql.Plus(Sql.Column(nameof(Quotation.Subtotal)), Sql.Column(nameof(Quotation.TaxAmount)))));
        });

        b.Property(x => x.Number).HasMaxLength(QuotationFields.Number.MaxLength).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(QuotationFields.Currency.MaxLength).IsFixedLength().IsRequired();
        b.Property(x => x.TaxRate).HasPrecision(ColumnTypes.RatePrecision, ColumnTypes.RateScale);
        b.Property(x => x.RejectionReason).HasMaxLength(QuotationFields.RejectionReason.MaxLength);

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
        b.ToTable(Tables.QuotationLines, Schemas.Sales, t => t.HasCheckConstraint(ConstraintNames.QuotationLinesQuantity,
            Sql.GreaterThan(Sql.Column(nameof(QuotationLine.Quantity)), Sql.Value(decimal.Zero))));
        b.Property(x => x.Description).HasMaxLength(QuotationLineFields.Description.MaxLength).IsRequired();
        b.Property(x => x.Quantity).HasPrecision(ColumnTypes.MeasurePrecision, ColumnTypes.MeasureScale);
    }
}

internal sealed class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrder>
{
    public void Configure(EntityTypeBuilder<SalesOrder> b)
    {
        b.ToTable(Tables.SalesOrders, Schemas.Sales);
        b.Property(x => x.Number).HasMaxLength(SalesOrderFields.Number.MaxLength).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(SalesOrderFields.Currency.MaxLength).IsFixedLength().IsRequired();
        b.Property(x => x.CancellationReason).HasMaxLength(SalesOrderFields.CancellationReason.MaxLength);
        b.OwnsAddress(x => x.Origin, ColumnPrefixes.Origin);
        b.OwnsAddress(x => x.Destination, ColumnPrefixes.Destination);
        b.OwnsCargo(x => x.Cargo);

        b.HasIndex(x => x.Number).IsUnique();
        // One order per quotation.
        b.HasIndex(x => x.QuotationId).IsUnique();
        b.HasIndex(x => new { x.CustomerId, x.Status });

        b.HasOne<Quotation>().WithMany().HasForeignKey(x => x.QuotationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}
