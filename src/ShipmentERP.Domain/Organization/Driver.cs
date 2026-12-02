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
        EmployeeId = Guard.NotEmpty(employeeId, DriverFields.EmployeeId),
        LicenseNumber = Guard.NotEmpty(licenseNumber, DriverFields.LicenseNumber),
        LicenseExpiry = licenseExpiry,
        IsAvailable = true
    };

    public static Driver CreateExternal(Guid carrierVendorId, string name, string? phone, string licenseNumber, DateOnly licenseExpiry) => new()
    {
        Type = DriverType.External,
        CarrierVendorId = Guard.NotEmpty(carrierVendorId, DriverFields.CarrierVendorId),
        ExternalName = Guard.NotEmpty(name, DriverFields.ExternalName),
        ExternalPhone = Guard.Optional(phone, DriverFields.ExternalPhone),
        LicenseNumber = Guard.NotEmpty(licenseNumber, DriverFields.LicenseNumber),
        LicenseExpiry = licenseExpiry,
        IsAvailable = true
    };

    public void EnsureCanDrive(DateOnly onDate)
    {
        if (!IsAvailable)
            throw new BusinessRuleException(DriverErrors.NotAvailable);
        if (LicenseExpiry < onDate)
            throw new BusinessRuleException(DriverErrors.LicenseExpired);
    }

    public void RenewLicense(string licenseNumber, DateOnly licenseExpiry, DateOnly today)
    {
        if (licenseExpiry <= today)
            throw new BusinessRuleException(DriverErrors.ExpiryNotInFuture);
        LicenseNumber = Guard.NotEmpty(licenseNumber, DriverFields.LicenseNumber);
        LicenseExpiry = licenseExpiry;
    }

    public void MarkBusy() => IsAvailable = false;

    public void MarkAvailable() => IsAvailable = true;
}
