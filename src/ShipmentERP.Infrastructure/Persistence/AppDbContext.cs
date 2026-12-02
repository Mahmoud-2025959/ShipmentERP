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
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Notifications;
using ShipmentERP.Domain.Warehousing;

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
    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<VendorEvaluation> VendorEvaluations => Set<VendorEvaluation>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<VendorContract> VendorContracts => Set<VendorContract>();
    public DbSet<CustomerContract> CustomerContracts => Set<CustomerContract>();
    public DbSet<CustomerInteraction> CustomerInteractions => Set<CustomerInteraction>();
    public DbSet<CustomerInvoice> CustomerInvoices => Set<CustomerInvoice>();
    public DbSet<VendorInvoice> VendorInvoices => Set<VendorInvoice>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(ColumnTypes.MoneyPrecision, ColumnTypes.MoneyScale);
        configurationBuilder.Properties<string>().HaveMaxLength(ColumnTypes.DefaultStringMaxLength);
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
            b.ToTable(Tables.Users, Schemas.Identity);
            b.Property(u => u.FullName).HasMaxLength(FieldLengths.PersonName).IsRequired();
        });
        builder.Entity<ApplicationRole>(b =>
        {
            b.ToTable(Tables.Roles, Schemas.Identity);
            b.Property(r => r.Description).HasMaxLength(FieldLengths.Description);
        });
        builder.Entity<IdentityUserRole<Guid>>().ToTable(Tables.UserRoles, Schemas.Identity);
        builder.Entity<IdentityUserClaim<Guid>>().ToTable(Tables.UserClaims, Schemas.Identity);
        builder.Entity<IdentityUserLogin<Guid>>().ToTable(Tables.UserLogins, Schemas.Identity);
        builder.Entity<IdentityUserToken<Guid>>().ToTable(Tables.UserTokens, Schemas.Identity);
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable(Tables.RoleClaims, Schemas.Identity);
    }
}
