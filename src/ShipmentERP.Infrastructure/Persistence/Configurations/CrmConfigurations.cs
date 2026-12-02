using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.ToTable(Tables.Customers, Schemas.Crm, t =>
        {
            t.HasCheckConstraint(ConstraintNames.CustomersCreditLimit,
                Sql.GreaterOrEqual(Sql.Column(nameof(Customer.CreditLimit)), Sql.Value(decimal.Zero)));
            t.HasCheckConstraint(ConstraintNames.CustomersPaymentTerms, Sql.Between(
                Sql.Column(nameof(Customer.PaymentTermsDays)),
                Sql.Value(Customer.MinPaymentTermsDays),
                Sql.Value(Customer.MaxPaymentTermsDays)));
        });

        b.Property(x => x.Code).HasMaxLength(CustomerFields.Code.MaxLength).IsRequired();
        b.Property(x => x.Name).HasMaxLength(CustomerFields.Name.MaxLength).IsRequired();
        b.Property(x => x.Email).HasMaxLength(CustomerFields.Email.MaxLength).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(CustomerFields.Phone.MaxLength);
        b.Property(x => x.TaxNumber).HasMaxLength(CustomerFields.TaxNumber.MaxLength);
        b.OwnsAddress(x => x.BillingAddress, ColumnPrefixes.Billing);

        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => x.Name);

        b.HasMany(x => x.Contacts).WithOne().HasForeignKey(c => c.CustomerId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Contacts).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class CustomerContactConfiguration : IEntityTypeConfiguration<CustomerContact>
{
    public void Configure(EntityTypeBuilder<CustomerContact> b)
    {
        b.ToTable(Tables.CustomerContacts, Schemas.Crm);
        b.Property(x => x.FullName).HasMaxLength(CustomerContactFields.FullName.MaxLength).IsRequired();
        b.Property(x => x.Email).HasMaxLength(CustomerContactFields.Email.MaxLength).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(CustomerContactFields.Phone.MaxLength);
        b.Property(x => x.JobTitle).HasMaxLength(CustomerContactFields.JobTitle.MaxLength);

        b.HasIndex(x => new { x.CustomerId, x.Email }).IsUnique();

        // At most one primary contact per customer.
        b.HasIndex(x => x.CustomerId, ConstraintNames.CustomerContactsPrimary)
            .IsUnique()
            .HasFilter(Sql.Equal(Sql.Column(nameof(CustomerContact.IsPrimary)), Sql.True));
    }
}

internal sealed class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> b)
    {
        b.ToTable(Tables.Vendors, Schemas.Vendors);
        b.Property(x => x.Code).HasMaxLength(VendorFields.Code.MaxLength).IsRequired();
        b.Property(x => x.Name).HasMaxLength(VendorFields.Name.MaxLength).IsRequired();
        b.Property(x => x.Email).HasMaxLength(VendorFields.Email.MaxLength).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(VendorFields.Phone.MaxLength);
        b.Property(x => x.TaxNumber).HasMaxLength(VendorFields.TaxNumber.MaxLength);
        b.Property(x => x.BlockReason).HasMaxLength(VendorFields.BlockReason.MaxLength);
        b.Ignore(x => x.IsCarrier);
        b.OwnsAddress(x => x.Address, ColumnPrefixes.None);

        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => new { x.Type, x.Status });
    }
}
