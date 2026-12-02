using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.ValueObjects;
using ShipmentERP.Domain.Vendors;
using ShipmentERP.Infrastructure.Identity;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Infrastructure.Persistence.Seed;

/// <summary>
/// Applies migrations, keeps role permissions in sync and seeds realistic demo data for an
/// Egyptian shipment company. Business data is created through domain factories so every
/// seeded record obeys the same rules as data entered through the API.
/// </summary>
public sealed class DbInitializer
{
    public const string DemoPassword = "Passw0rd!";

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ILogger<DbInitializer> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly DemoHistorySeeder _history;
    private readonly AgreementsSeeder _agreements;

    public DbInitializer(
        AppDbContext db, UserManager<ApplicationUser> userManager, RoleManager<ApplicationRole> roleManager, ILogger<DbInitializer> logger,
        TimeProvider timeProvider, DemoHistorySeeder history, AgreementsSeeder agreements)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
        _timeProvider = timeProvider;
        _history = history;
        _agreements = agreements;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _db.Database.MigrateAsync(cancellationToken);
        await SyncRolesAsync();

        if (!await _db.Companies.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Seeding demo data");
            await SeedBusinessDataAsync(cancellationToken);
        }

        await SeedWarehousesAsync(cancellationToken);
        await _history.SeedAsync(cancellationToken);
        await _agreements.SeedAsync(cancellationToken);
    }

    /// <summary>
    /// Warehouses and opening stock. Runs on its own so databases seeded before the Warehouse module existed get them too.
    /// </summary>
    private async Task SeedWarehousesAsync(CancellationToken ct)
    {
        if (await _db.Warehouses.AnyAsync(ct))
            return;

        var customers = await _db.Customers.ToDictionaryAsync(c => c.Code, ct);
        var storageProvider = await _db.Vendors.FirstOrDefaultAsync(v => v.Code == SeedCodes.StorageProvider, ct);
        if (customers.Count == 0 || storageProvider is null)
            return;

        _logger.LogInformation("Seeding warehouses and opening stock");

        var cairo = Warehouse.Create("WH-CAI", "Cairo Ring Road Hub", Address.Create("Ring Road km 20", "Cairo", "Egypt"), 5_000m);
        var alexandria = Warehouse.Create("WH-ALX", "Alexandria Port Warehouse", Address.Create("El Max Port Road", "Alexandria", "Egypt"), 3_000m);
        var ismailia = Warehouse.Create("WH-ISM", "Ismailia Free Zone (rented)", Address.Create("Free Zone Block 7", "Ismailia", "Egypt"),
            2_000m, storageProvider.Id);
        _db.Warehouses.AddRange(cairo, alexandria, ismailia);

        var now = _timeProvider.UtcNow();
        (Warehouse Warehouse, string Customer, string Sku, string Description, decimal VolumeCbm, decimal Quantity)[] openingStock =
        {
            (cairo, "C-1001", "TV-55", "LED TV 55 inch, boxed", 0.25m, 400m),
            (cairo, "C-1001", "LAPTOP-15", "Laptop 15 inch, boxed", 0.02m, 1_000m),
            (cairo, "C-1004", "RICE-25KG", "Rice bag 25 kg", 0.04m, 3_000m),
            (alexandria, "C-1002", "FABRIC-ROLL", "Cotton fabric roll", 0.10m, 2_000m),
            (ismailia, "C-1003", "VACCINE-BOX", "Cold-chain vaccine box", 0.01m, 5_000m)
        };

        foreach (var line in openingStock)
        {
            var item = InventoryItem.Register(line.Warehouse.Id, customers[line.Customer].Id, line.Sku, line.Description, line.VolumeCbm);
            item.Receive(line.Quantity, SeedCodes.OpeningStockReference, now);
            _db.InventoryItems.Add(item);
        }

        await _db.SaveChangesAsync(ct);
    }

    private async Task SyncRolesAsync()
    {
        foreach (var roleName in Roles.All)
        {
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role is null)
            {
                role = new ApplicationRole(roleName);
                await EnsureSucceeded(_roleManager.CreateAsync(role), $"create role {roleName}");
            }

            var current = (await _roleManager.GetClaimsAsync(role))
                .Where(c => c.Type == Permissions.ClaimType)
                .Select(c => c.Value)
                .ToHashSet();
            var wanted = Permissions.ByRole[roleName].ToHashSet();

            foreach (var permission in wanted.Except(current))
                await EnsureSucceeded(_roleManager.AddClaimAsync(role, new Claim(Permissions.ClaimType, permission)), $"grant {permission}");
            foreach (var permission in current.Except(wanted))
                await EnsureSucceeded(_roleManager.RemoveClaimAsync(role, new Claim(Permissions.ClaimType, permission)), $"revoke {permission}");
        }
    }

    private async Task SeedBusinessDataAsync(CancellationToken ct)
    {
        // ---------- Organization ----------
        var company = Company.Create("Nile Express Logistics", "EGP", "EG-300-123-456");
        _db.Companies.Add(company);

        var departments = new Dictionary<string, Department>();
        foreach (var (code, name) in new[]
                 {
                     ("MGMT", "Management"), ("SALES", "Sales & CRM"), ("OPS", "Operations"), ("WH", "Warehouse"),
                     ("PROC", "Procurement"), ("FIN", "Finance & Accounting"), ("HR", "Human Resources"),
                     ("VEND", "Vendor Management"), ("ADMIN", "Administration")
                 })
        {
            departments[code] = Department.Create(company.Id, code, name);
        }
        _db.Departments.AddRange(departments.Values);

        var positions = new Dictionary<string, JobPosition>
        {
            ["GM"] = JobPosition.Create(departments["MGMT"].Id, "General Manager"),
            ["SM"] = JobPosition.Create(departments["SALES"].Id, "Sales Manager"),
            ["SA"] = JobPosition.Create(departments["SALES"].Id, "Sales Agent"),
            ["OM"] = JobPosition.Create(departments["OPS"].Id, "Operations Manager"),
            ["OA"] = JobPosition.Create(departments["OPS"].Id, "Operations Agent"),
            ["DRV"] = JobPosition.Create(departments["OPS"].Id, "Driver"),
            ["WC"] = JobPosition.Create(departments["WH"].Id, "Warehouse Clerk"),
            ["PO"] = JobPosition.Create(departments["PROC"].Id, "Procurement Officer"),
            ["FO"] = JobPosition.Create(departments["FIN"].Id, "Finance Officer"),
            ["HRO"] = JobPosition.Create(departments["HR"].Id, "HR Officer"),
            ["SYS"] = JobPosition.Create(departments["ADMIN"].Id, "System Administrator")
        };
        _db.JobPositions.AddRange(positions.Values);

        var hireDate = new DateOnly(2024, 1, 15);
        Employee Hire(string no, string first, string last, string dept, string pos) =>
            Employee.Hire(no, first, last, $"{first}.{last}@nileexpress.test".ToLowerInvariant(), "+20 100 000 " + no[^3..],
                departments[dept].Id, positions[pos].Id, hireDate);

        var staff = new (Employee Employee, string Role)[]
        {
            (Hire("E001", "Karim", "Fathy", "MGMT", "GM"), Roles.GeneralManager),
            (Hire("E002", "Mona", "Adel", "SALES", "SM"), Roles.SalesManager),
            (Hire("E003", "Omar", "Saeed", "SALES", "SA"), Roles.SalesAgent),
            (Hire("E004", "Hany", "Mostafa", "OPS", "OM"), Roles.OperationsManager),
            (Hire("E005", "Sara", "Nabil", "OPS", "OA"), Roles.OperationsAgent),
            (Hire("E006", "Youssef", "Ali", "WH", "WC"), Roles.WarehouseClerk),
            (Hire("E007", "Dina", "Samir", "PROC", "PO"), Roles.ProcurementOfficer),
            (Hire("E008", "Ahmed", "Gamal", "FIN", "FO"), Roles.FinanceOfficer),
            (Hire("E009", "Nour", "Hassan", "HR", "HRO"), Roles.HrOfficer),
            (Hire("E010", "Tarek", "Ibrahim", "ADMIN", "SYS"), Roles.Admin)
        };
        var driverEmployees = new[]
        {
            Hire("E011", "Mahmoud", "Reda", "OPS", "DRV"),
            Hire("E012", "Islam", "Kamal", "OPS", "DRV"),
            Hire("E013", "Walid", "Sherif", "OPS", "DRV")
        };
        _db.Employees.AddRange(staff.Select(s => s.Employee));
        _db.Employees.AddRange(driverEmployees);

        // ---------- Vendors & drivers ----------
        var fastLane = Vendor.Register(SeedCodes.FastLaneCarrier, "FastLane Trucking", VendorType.Carrier, "ops@fastlane.test", "+20 2 2345 6789",
            Address.Create("12 Industrial Zone", "10th of Ramadan", "Egypt"), "EG-411-000-111");
        var sinai = Vendor.Register(SeedCodes.SinaiCarrier, "Sinai Freight Co.", VendorType.Carrier, "dispatch@sinaifreight.test", "+20 69 360 1122",
            Address.Create("Port Road 4", "Suez", "Egypt"), "EG-411-000-222");
        var deltaHaulage = Vendor.Register("V-CAR-03", "Delta Haulage", VendorType.Carrier, "info@deltahaulage.test", null,
            Address.Create("Ring Road km 12", "Tanta", "Egypt"));
        var canal = Vendor.Register(SeedCodes.StorageProvider, "Canal Storage Services", VendorType.WarehouseProvider, "contact@canalstorage.test", "+20 64 333 4455",
            Address.Create("Free Zone Block 7", "Ismailia", "Egypt"), "EG-411-000-333");
        fastLane.Approve();
        sinai.Approve();
        canal.Approve(); // Delta Haulage stays pending to demonstrate vendor approval
        _db.Vendors.AddRange(fastLane, sinai, deltaHaulage, canal);

        var licenseExpiry = new DateOnly(2028, 12, 31);
        _db.Drivers.AddRange(
            Driver.CreateInternal(driverEmployees[0].Id, "EG-DL-100201", licenseExpiry),
            Driver.CreateInternal(driverEmployees[1].Id, "EG-DL-100202", licenseExpiry),
            Driver.CreateInternal(driverEmployees[2].Id, "EG-DL-100203", licenseExpiry),
            Driver.CreateExternal(fastLane.Id, "Hassan Mahmoud", "+20 111 222 3333", "EG-DL-200301", licenseExpiry),
            Driver.CreateExternal(sinai.Id, "Ramy Fouad", "+20 122 333 4444", "EG-DL-200302", licenseExpiry));

        // ---------- Customers ----------
        var delta = Customer.Create(SeedCodes.DeltaCustomer, "Delta Electronics", "procurement@deltaelectronics.test", "+20 2 2790 1000",
            Address.Create("90 Street, Fifth Settlement", "New Cairo", "Egypt"), 500_000m, 30, "EG-200-555-001");
        delta.AddContact("Rania Farouk", "rania.farouk@deltaelectronics.test", "+20 100 111 2222", "Logistics Manager", true);
        delta.AddContact("Sherif Lotfy", "sherif.lotfy@deltaelectronics.test", null, "Accountant", false);

        var alexTextiles = Customer.Create("C-1002", "Alexandria Textiles", "orders@alextextiles.test", "+20 3 480 2000",
            Address.Create("Borg El Arab Industrial Area", "Alexandria", "Egypt"), 250_000m, 45, "EG-200-555-002");
        alexTextiles.AddContact("Hoda Mansour", "hoda.mansour@alextextiles.test", "+20 101 222 3333", "Supply Chain Lead", true);

        var redSeaPharma = Customer.Create(SeedCodes.RedSeaCustomer, "Red Sea Pharma", "supply@redseapharma.test", "+20 65 344 3000",
            Address.Create("El Kawther District", "Hurghada", "Egypt"), 750_000m, 30, "EG-200-555-003");
        redSeaPharma.AddContact("Mostafa Zaki", "mostafa.zaki@redseapharma.test", "+20 102 333 4444", "Distribution Manager", true);

        var gizaFoods = Customer.Create("C-1004", "Giza Foods", "logistics@gizafoods.test", "+20 2 3850 4000",
            Address.Create("6th of October Industrial Zone 3", "Giza", "Egypt"), 150_000m, 15);
        gizaFoods.AddContact("Laila Amin", "laila.amin@gizafoods.test", "+20 103 444 5555", "Purchasing Officer", true);

        _db.Customers.AddRange(delta, alexTextiles, redSeaPharma, gizaFoods);

        // ---------- Approval policies (configurable per role / department) ----------
        _db.ApprovalPolicies.AddRange(
            ApprovalPolicy.Create("Quotations below 50K", ApprovableDocumentType.Quotation, 0m, 50_000m, Roles.SalesManager, departments["SALES"].Id),
            ApprovalPolicy.Create("Quotations 50K and above", ApprovableDocumentType.Quotation, 50_000m, null, Roles.GeneralManager),
            ApprovalPolicy.Create("Purchase orders below 20K", ApprovableDocumentType.PurchaseOrder, 0m, 20_000m, Roles.OperationsManager, departments["OPS"].Id),
            ApprovalPolicy.Create("Purchase orders 20K and above", ApprovableDocumentType.PurchaseOrder, 20_000m, null, Roles.GeneralManager),
            ApprovalPolicy.Create("Vendor invoices", ApprovableDocumentType.VendorInvoice, 0m, null, Roles.FinanceOfficer, departments["FIN"].Id));

        await _db.SaveChangesAsync(ct);

        // ---------- Users (one per business role, linked to their employee record) ----------
        foreach (var (employee, role) in staff)
        {
            var user = new ApplicationUser
            {
                UserName = employee.Email,
                Email = employee.Email,
                EmailConfirmed = true,
                FullName = employee.FullName,
                EmployeeId = employee.Id,
                DepartmentId = employee.DepartmentId
            };
            await EnsureSucceeded(_userManager.CreateAsync(user, DemoPassword), $"create user {employee.Email}");
            await EnsureSucceeded(_userManager.AddToRoleAsync(user, role), $"add {employee.Email} to {role}");
        }
    }

    private static async Task EnsureSucceeded(Task<IdentityResult> operation, string description)
    {
        var result = await operation;
        if (!result.Succeeded)
            throw new InvalidOperationException($"Seeding failed to {description}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
    }
}

public static class DbInitializerExtensions
{
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DbInitializer>();
        await initializer.InitializeAsync(cancellationToken);
    }
}
