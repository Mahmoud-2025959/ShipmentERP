using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> b)
    {
        b.ToTable("Companies", Schemas.Organization);
        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.TaxNumber).HasMaxLength(50);
        b.Property(x => x.BaseCurrency).HasMaxLength(3).IsFixedLength().IsRequired();
    }
}

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> b)
    {
        b.ToTable("Departments", Schemas.Organization);
        b.Property(x => x.Code).HasMaxLength(20).IsRequired();
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        b.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class JobPositionConfiguration : IEntityTypeConfiguration<JobPosition>
{
    public void Configure(EntityTypeBuilder<JobPosition> b)
    {
        b.ToTable("JobPositions", Schemas.Organization);
        b.Property(x => x.Title).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.DepartmentId, x.Title }).IsUnique();
        b.HasOne<Department>().WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> b)
    {
        b.ToTable("Employees", Schemas.Organization);
        b.Property(x => x.EmployeeNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(30);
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
        b.ToTable("Drivers", Schemas.Organization, t =>
        {
            // Exactly one owner: an employee (internal) or a carrier vendor (external).
            t.HasCheckConstraint("CK_Drivers_Owner",
                "([Type] = 1 AND [EmployeeId] IS NOT NULL AND [CarrierVendorId] IS NULL) OR " +
                "([Type] = 2 AND [CarrierVendorId] IS NOT NULL AND [EmployeeId] IS NULL AND [ExternalName] IS NOT NULL)");
        });
        b.Property(x => x.ExternalName).HasMaxLength(150);
        b.Property(x => x.ExternalPhone).HasMaxLength(30);
        b.Property(x => x.LicenseNumber).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.LicenseNumber).IsUnique();
        b.HasIndex(x => x.EmployeeId).IsUnique().HasFilter("[EmployeeId] IS NOT NULL");
        b.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.CarrierVendorId).OnDelete(DeleteBehavior.Restrict);
    }
}
