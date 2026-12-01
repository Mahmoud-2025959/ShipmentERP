using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Administration;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.Vendors;
using ShipmentERP.Infrastructure.Identity;
using ShipmentERP.Infrastructure.Persistence.Outbox;

namespace ShipmentERP.Infrastructure.Persistence;

public sealed class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>, IApplicationDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<JobPosition> JobPositions => Set<JobPosition>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Driver> Drivers => Set<Driver>();

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerContact> CustomerContacts => Set<CustomerContact>();
    public DbSet<ShipmentRequest> ShipmentRequests => Set<ShipmentRequest>();
    public DbSet<Quotation> Quotations => Set<Quotation>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();

    public DbSet<Vendor> Vendors => Set<Vendor>();

    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentTracking> ShipmentTrackingEvents => Set<ShipmentTracking>();

    public DbSet<ApprovalPolicy> ApprovalPolicies => Set<ApprovalPolicy>();
    public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<string>().HaveMaxLength(256);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureIdentityTables(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var sequence in Enum.GetNames<DocumentSequence>())
            builder.HasSequence<long>(sequence, Schemas.Numbering).StartsAt(1).IncrementsBy(1);

        // Domain-wide conventions for every Entity:
        // - Ids are generated in the domain (Guid), never by the database. Without this EF would treat a new
        //   child added to an existing aggregate (e.g. a tracking event) as an UPDATE instead of an INSERT.
        // - Domain events are in-memory only (they are persisted through the outbox, not as columns).
        foreach (var entityType in builder.Model.GetEntityTypes()
                     .Where(t => !t.IsOwned() && typeof(Entity).IsAssignableFrom(t.ClrType))
                     .ToList())
        {
            builder.Entity(entityType.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
            builder.Entity(entityType.ClrType).Ignore(nameof(Entity.DomainEvents));
        }
    }

    private static void ConfigureIdentityTables(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(b =>
        {
            b.ToTable("Users", Schemas.Identity);
            b.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        });
        builder.Entity<ApplicationRole>(b =>
        {
            b.ToTable("Roles", Schemas.Identity);
            b.Property(r => r.Description).HasMaxLength(500);
        });
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles", Schemas.Identity);
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims", Schemas.Identity);
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins", Schemas.Identity);
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens", Schemas.Identity);
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims", Schemas.Identity);
    }
}
