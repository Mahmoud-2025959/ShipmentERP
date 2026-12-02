using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> b)
    {
        b.ToTable(Tables.AttendanceRecords, Schemas.Organization, t =>
            t.HasCheckConstraint(ConstraintNames.AttendanceRecordsTimes, Sql.Or(
                Sql.IsNull(Sql.Column(nameof(AttendanceRecord.CheckOutUtc))),
                Sql.GreaterOrEqual(Sql.Column(nameof(AttendanceRecord.CheckOutUtc)), Sql.Column(nameof(AttendanceRecord.CheckInUtc))))));

        b.Property(x => x.Note).HasMaxLength(AttendanceFields.Note.MaxLength);
        b.Ignore(x => x.WorkedHours);

        // One record per employee per working day.
        b.HasIndex(x => new { x.EmployeeId, x.WorkDate }).IsUnique();
        b.HasIndex(x => new { x.WorkDate, x.Status });

        b.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class VendorContractConfiguration : IEntityTypeConfiguration<VendorContract>
{
    public void Configure(EntityTypeBuilder<VendorContract> b)
    {
        b.ToTable(Tables.VendorContracts, Schemas.Vendors, t =>
            t.HasCheckConstraint(ConstraintNames.VendorContractsPeriod,
                Sql.GreaterOrEqual(Sql.Column(nameof(VendorContract.EndDate)), Sql.Column(nameof(VendorContract.StartDate)))));

        b.Property(x => x.Number).HasMaxLength(VendorContractFields.Number.MaxLength).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(VendorContractFields.Currency.MaxLength).IsFixedLength().IsRequired();
        b.Property(x => x.TerminationReason).HasMaxLength(VendorContractFields.TerminationReason.MaxLength);

        b.HasIndex(x => x.Number).IsUnique();
        b.HasIndex(x => new { x.VendorId, x.Status, x.StartDate, x.EndDate });   // effective contract lookup when quoting

        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Rates).WithOne().HasForeignKey(r => r.VendorContractId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.Rates).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class VendorServiceRateConfiguration : IEntityTypeConfiguration<VendorServiceRate>
{
    public void Configure(EntityTypeBuilder<VendorServiceRate> b)
    {
        b.ToTable(Tables.VendorServiceRates, Schemas.Vendors, t =>
        {
            t.HasCheckConstraint(ConstraintNames.VendorServiceRatesRate,
                Sql.GreaterThan(Sql.Column(nameof(VendorServiceRate.RatePerKg)), Sql.Value(decimal.Zero)));
            t.HasCheckConstraint(ConstraintNames.VendorServiceRatesTransitDays,
                Sql.GreaterThan(Sql.Column(nameof(VendorServiceRate.TransitDays)), Sql.Value(default(int))));
        });

        b.Property(x => x.OriginCity).HasMaxLength(VendorServiceRateFields.OriginCity.MaxLength).IsRequired();
        b.Property(x => x.DestinationCity).HasMaxLength(VendorServiceRateFields.DestinationCity.MaxLength).IsRequired();
        b.Property(x => x.RatePerKg).HasPrecision(ColumnTypes.RatePrecision, ColumnTypes.RateScale);

        b.HasIndex(x => new { x.VendorContractId, x.OriginCity, x.DestinationCity }).IsUnique();
    }
}

internal sealed class CustomerContractConfiguration : IEntityTypeConfiguration<CustomerContract>
{
    public void Configure(EntityTypeBuilder<CustomerContract> b)
    {
        b.ToTable(Tables.CustomerContracts, Schemas.Crm, t =>
        {
            t.HasCheckConstraint(ConstraintNames.CustomerContractsPeriod,
                Sql.GreaterOrEqual(Sql.Column(nameof(CustomerContract.EndDate)), Sql.Column(nameof(CustomerContract.StartDate))));
            t.HasCheckConstraint(ConstraintNames.CustomerContractsDiscount,
                Sql.Between(Sql.Column(nameof(CustomerContract.DiscountRate)), Sql.Value(decimal.Zero), Sql.Value(CustomerContract.MaxDiscountRate)));
        });

        b.Property(x => x.Number).HasMaxLength(CustomerContractFields.Number.MaxLength).IsRequired();
        b.Property(x => x.Terms).HasMaxLength(CustomerContractFields.Terms.MaxLength);
        b.Property(x => x.TerminationReason).HasMaxLength(CustomerContractFields.TerminationReason.MaxLength);
        b.Property(x => x.DiscountRate).HasPrecision(ColumnTypes.RatePrecision, ColumnTypes.RateScale);

        b.HasIndex(x => x.Number).IsUnique();
        b.HasIndex(x => new { x.CustomerId, x.Status });

        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerInteractionConfiguration : IEntityTypeConfiguration<CustomerInteraction>
{
    public void Configure(EntityTypeBuilder<CustomerInteraction> b)
    {
        b.ToTable(Tables.CustomerInteractions, Schemas.Crm);

        b.Property(x => x.Subject).HasMaxLength(CustomerInteractionFields.Subject.MaxLength).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(CustomerInteractionFields.Notes.MaxLength);

        b.HasIndex(x => new { x.CustomerId, x.OccurredAtUtc });

        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<CustomerContact>().WithMany().HasForeignKey(x => x.ContactId).OnDelete(DeleteBehavior.Restrict);
    }
}
