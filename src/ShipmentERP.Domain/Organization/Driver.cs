using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Organization;

public sealed class Driver : AuditableEntity
{
    public DriverType Type { get; private set; }
    public Guid? EmployeeId { get; private set; }
    public Guid? CarrierVendorId { get; private set; }
    /// <summary>Only for external drivers. Internal drivers take their name from Employee (no duplication).</summary>
    public string? ExternalName { get; private set; }
    public string? ExternalPhone { get; private set; }
    public string LicenseNumber { get; private set; } = default!;
    public DateOnly LicenseExpiry { get; private set; }
    public bool IsAvailable { get; private set; }

    private Driver() { }

    public static Driver CreateInternal(Guid employeeId, string licenseNumber, DateOnly licenseExpiry) => new()
    {
        Type = DriverType.Internal,
        EmployeeId = Guard.NotEmpty(employeeId, "Driver.EmployeeId"),
        LicenseNumber = Guard.NotEmpty(licenseNumber, "Driver.LicenseNumber", 50),
        LicenseExpiry = licenseExpiry,
        IsAvailable = true
    };

    public static Driver CreateExternal(Guid carrierVendorId, string name, string? phone, string licenseNumber, DateOnly licenseExpiry) => new()
    {
        Type = DriverType.External,
        CarrierVendorId = Guard.NotEmpty(carrierVendorId, "Driver.CarrierVendorId"),
        ExternalName = Guard.NotEmpty(name, "Driver.Name", 150),
        ExternalPhone = Guard.Optional(phone, "Driver.Phone", 30),
        LicenseNumber = Guard.NotEmpty(licenseNumber, "Driver.LicenseNumber", 50),
        LicenseExpiry = licenseExpiry,
        IsAvailable = true
    };

    public void EnsureCanDrive(DateOnly onDate)
    {
        if (!IsAvailable)
            throw new BusinessRuleException("Driver.NotAvailable", "Driver is not available.");
        if (LicenseExpiry < onDate)
            throw new BusinessRuleException("Driver.LicenseExpired", "Driver license is expired.");
    }

    public void MarkBusy() => IsAvailable = false;

    public void MarkAvailable() => IsAvailable = true;
}
