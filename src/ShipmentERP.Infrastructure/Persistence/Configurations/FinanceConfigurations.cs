using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

/// <summary>Columns, checks and indexes every invoice table shares (see <see cref="Invoice"/>).</summary>
internal static class InvoiceConfiguration
{
    public static void ConfigureInvoice<TInvoice>(this EntityTypeBuilder<TInvoice> b) where TInvoice : Invoice
    {
        b.Property(x => x.Number).HasMaxLength(InvoiceFields.Number.MaxLength).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(InvoiceFields.Currency.MaxLength).IsFixedLength().IsRequired();
        b.Ignore(x => x.Outstanding);
        b.Ignore(x => x.IsFullyPaid);

        b.HasIndex(x => x.Number).IsUnique();
    }

    /// <summary>AmountPaid stays between 0 and Total; DueDate is on or after InvoiceDate.</summary>
    public static void HasInvoiceChecks<TInvoice>(this TableBuilder<TInvoice> t, string amountPaidCheck, string datesCheck)
        where TInvoice : Invoice
    {
        t.HasCheckConstraint(amountPaidCheck, Sql.Between(
            Sql.Column(nameof(Invoice.AmountPaid)), Sql.Value(decimal.Zero), Sql.Column(nameof(Invoice.Total))));
        t.HasCheckConstraint(datesCheck, Sql.GreaterOrEqual(
            Sql.Column(nameof(Invoice.DueDate)), Sql.Column(nameof(Invoice.InvoiceDate))));
    }
}

internal sealed class CustomerInvoiceConfiguration : IEntityTypeConfiguration<CustomerInvoice>
{
    public void Configure(EntityTypeBuilder<CustomerInvoice> b)
    {
        b.ToTable(Tables.CustomerInvoices, Schemas.Finance, t =>
        {
            t.HasInvoiceChecks(ConstraintNames.CustomerInvoicesAmountPaid, ConstraintNames.CustomerInvoicesDates);
            t.HasCheckConstraint(ConstraintNames.CustomerInvoicesTotal, Sql.Equal(
                Sql.Column(nameof(CustomerInvoice.Total)),
                Sql.Plus(Sql.Column(nameof(CustomerInvoice.Subtotal)), Sql.Column(nameof(CustomerInvoice.TaxAmount)))));
        });

        b.ConfigureInvoice();
        b.Property(x => x.CancellationReason).HasMaxLength(CustomerInvoiceFields.CancellationReason.MaxLength);

        b.HasIndex(x => new { x.Status, x.DueDate });      // receivables ageing / overdue list
        b.HasIndex(x => new { x.CustomerId, x.InvoiceDate });
        b.HasIndex(x => x.InvoiceDate);                   // revenue by month

        // One invoice per shipment unless it was cancelled.
        b.HasIndex(x => x.ShipmentId, ConstraintNames.CustomerInvoicesActivePerShipment)
            .IsUnique()
            .HasFilter(Sql.In(Sql.Column(nameof(CustomerInvoice.Status)),
                CustomerInvoice.ActiveStatuses.Select(s => Sql.EnumValue(s)).ToArray()));

        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Shipment>().WithMany().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<SalesOrder>().WithMany().HasForeignKey(x => x.SalesOrderId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class VendorInvoiceConfiguration : IEntityTypeConfiguration<VendorInvoice>
{
    public void Configure(EntityTypeBuilder<VendorInvoice> b)
    {
        b.ToTable(Tables.VendorInvoices, Schemas.Finance, t =>
            t.HasInvoiceChecks(ConstraintNames.VendorInvoicesAmountPaid, ConstraintNames.VendorInvoicesDates));

        b.ConfigureInvoice();
        b.Property(x => x.VendorReference).HasMaxLength(VendorInvoiceFields.VendorReference.MaxLength).IsRequired();
        b.Property(x => x.RejectionReason).HasMaxLength(VendorInvoiceFields.RejectionReason.MaxLength);

        b.HasIndex(x => new { x.VendorId, x.VendorReference }).IsUnique();   // the same vendor bill is recorded once
        b.HasIndex(x => new { x.Status, x.DueDate });                        // payables ageing
        b.HasIndex(x => x.ShipmentId);                                       // shipment profitability

        // One invoice per purchase order unless it was rejected.
        b.HasIndex(x => x.PurchaseOrderId, ConstraintNames.VendorInvoicesActivePerPurchaseOrder)
            .IsUnique()
            .HasFilter(Sql.In(Sql.Column(nameof(VendorInvoice.Status)),
                VendorInvoice.ActiveStatuses.Select(s => Sql.EnumValue(s)).ToArray()));

        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PurchaseOrder>().WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Shipment>().WithMany().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        var direction = Sql.Column(nameof(Payment.Direction));
        var customerInvoiceId = Sql.Column(nameof(Payment.CustomerInvoiceId));
        var vendorInvoiceId = Sql.Column(nameof(Payment.VendorInvoiceId));

        b.ToTable(Tables.Payments, Schemas.Finance, t =>
        {
            t.HasCheckConstraint(ConstraintNames.PaymentsAmount,
                Sql.GreaterThan(Sql.Column(nameof(Payment.Amount)), Sql.Value(decimal.Zero)));

            // Incoming money belongs to a customer invoice, outgoing money to a vendor invoice — never both.
            t.HasCheckConstraint(ConstraintNames.PaymentsTarget, Sql.Or(
                Sql.Group(Sql.And(Sql.Equal(direction, Sql.EnumValue(PaymentDirection.Incoming)),
                    Sql.IsNotNull(customerInvoiceId), Sql.IsNull(vendorInvoiceId))),
                Sql.Group(Sql.And(Sql.Equal(direction, Sql.EnumValue(PaymentDirection.Outgoing)),
                    Sql.IsNotNull(vendorInvoiceId), Sql.IsNull(customerInvoiceId)))));
        });

        b.Property(x => x.Number).HasMaxLength(PaymentFields.Number.MaxLength).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(PaymentFields.Currency.MaxLength).IsFixedLength().IsRequired();
        b.Property(x => x.Reference).HasMaxLength(PaymentFields.Reference.MaxLength);

        b.HasIndex(x => x.Number).IsUnique();
        b.HasIndex(x => new { x.Direction, x.PaidOn });   // cash in / cash out per period

        b.HasOne<CustomerInvoice>().WithMany().HasForeignKey(x => x.CustomerInvoiceId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<VendorInvoice>().WithMany().HasForeignKey(x => x.VendorInvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> b)
    {
        b.ToTable(Tables.Expenses, Schemas.Finance, t =>
            t.HasCheckConstraint(ConstraintNames.ExpensesAmount,
                Sql.GreaterThan(Sql.Column(nameof(Expense.Amount)), Sql.Value(decimal.Zero))));

        b.Property(x => x.Description).HasMaxLength(ExpenseFields.Description.MaxLength).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(ExpenseFields.Currency.MaxLength).IsFixedLength().IsRequired();

        b.HasIndex(x => x.ShipmentId);
        b.HasIndex(x => new { x.Category, x.IncurredOn });

        b.HasOne<Shipment>().WithMany().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
    }
}
