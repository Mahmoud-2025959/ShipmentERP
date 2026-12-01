using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.ToTable("Customers", Schemas.Crm, t =>
        {
            t.HasCheckConstraint("CK_Customers_CreditLimit", "[CreditLimit] >= 0");
            t.HasCheckConstraint("CK_Customers_PaymentTerms", "[PaymentTermsDays] BETWEEN 0 AND 365");
        });
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(30);
        b.Property(x => x.TaxNumber).HasMaxLength(50);
        b.OwnsAddress(x => x.BillingAddress, "Billing");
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
        b.ToTable("CustomerContacts", Schemas.Crm);
        b.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(30);
        b.Property(x => x.JobTitle).HasMaxLength(100);
        b.HasIndex(x => new { x.CustomerId, x.Email }).IsUnique();
        // At most one primary contact per customer.
        b.HasIndex(x => x.CustomerId, "UX_CustomerContacts_Primary").IsUnique().HasFilter("[IsPrimary] = 1");
    }
}

internal sealed class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> b)
    {
        b.ToTable("Vendors", Schemas.Vendors);
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(30);
        b.Property(x => x.TaxNumber).HasMaxLength(50);
        b.Property(x => x.BlockReason).HasMaxLength(500);
        b.Ignore(x => x.IsCarrier);
        b.OwnsAddress(x => x.Address, "");
        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => new { x.Type, x.Status });
    }
}
