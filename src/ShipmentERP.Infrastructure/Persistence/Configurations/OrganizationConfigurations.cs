using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> b)
    {
        b.ToTable(Tables.Companies, Schemas.Organization);
        b.Property(x => x.Name).HasMaxLength(CompanyFields.Name.MaxLength).IsRequired();
        b.Property(x => x.TaxNumber).HasMaxLength(CompanyFields.TaxNumber.MaxLength);
        b.Property(x => x.BaseCurrency).HasMaxLength(CompanyFields.BaseCurrency.MaxLength).IsFixedLength().IsRequired();
    }
}

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b)
    {
        b.ToTable(Tables.Departments, Schemas.Organization);
        b.Property(x => x.Code).HasMaxLength(DepartmentFields.Code.MaxLength).IsRequired();
        b.Property(x => x.Name).HasMaxLength(DepartmentFields.Name.MaxLength).IsRequired();
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class JobPositionConfiguration : IEntityTypeConfiguration<JobPosition>
{
    public void Configure(EntityTypeBuilder<JobPosition> b)
    {
        b.ToTable(Tables.JobPositions, Schemas.Organization);
        b.Property(x => x.Title).HasMaxLength(JobPositionFields.Title.MaxLength).IsRequired();
        b.HasIndex(x => new { x.DepartmentId, x.Title }).IsUnique();
        b.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> b)
    {
        b.ToTable(Tables.Employees, Schemas.Organization);
        b.Property(x => x.EmployeeNumber).HasMaxLength(EmployeeFields.EmployeeNumber.MaxLength).IsRequired();
        b.Property(x => x.FirstName).HasMaxLength(EmployeeFields.FirstName.MaxLength).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(EmployeeFields.LastName.MaxLength).IsRequired();
        b.Property(x => x.Email).HasMaxLength(EmployeeFields.Email.MaxLength).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(EmployeeFields.Phone.MaxLength);
        b.Ignore(x => x.FullName);

        b.HasIndex(x => x.EmployeeNumber).IsUnique();
        b.HasIndex(x => x.Email).IsUnique();
        b.HasIndex(x => x.DepartmentId);

        b.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<JobPosition>().WithMany().HasForeignKey(x => x.JobPositionId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> b)
    {
        // Exactly one owner: an employee (internal) or a carrier vendor (external).
        var type = Sql.Column(nameof(Driver.Type));
        var employeeId = Sql.Column(nameof(Driver.EmployeeId));
        var carrierVendorId = Sql.Column(nameof(Driver.CarrierVendorId));
        var externalName = Sql.Column(nameof(Driver.ExternalName));

        var internalDriver = Sql.And(
            Sql.Equal(type, Sql.EnumValue(DriverType.Internal)), Sql.IsNotNull(employeeId), Sql.IsNull(carrierVendorId));
        var externalDriver = Sql.And(
            Sql.Equal(type, Sql.EnumValue(DriverType.External)), Sql.IsNotNull(carrierVendorId), Sql.IsNull(employeeId), Sql.IsNotNull(externalName));

        b.ToTable(Tables.Drivers, Schemas.Organization, t =>
            t.HasCheckConstraint(ConstraintNames.DriversOwner, Sql.Or(Sql.Group(internalDriver), Sql.Group(externalDriver))));

        b.Property(x => x.ExternalName).HasMaxLength(DriverFields.ExternalName.MaxLength);
        b.Property(x => x.ExternalPhone).HasMaxLength(DriverFields.ExternalPhone.MaxLength);
        b.Property(x => x.LicenseNumber).HasMaxLength(DriverFields.LicenseNumber.MaxLength).IsRequired();

        b.HasIndex(x => x.LicenseNumber).IsUnique();
        b.HasIndex(x => x.EmployeeId).IsUnique().HasFilter(Sql.IsNotNull(employeeId));

        b.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.CarrierVendorId).OnDelete(DeleteBehavior.Restrict);
    }
}
