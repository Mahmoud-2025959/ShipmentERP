using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Organization;

public static class DriverErrors
{
    public static readonly Error NotAvailable = Error.For<Driver>(nameof(NotAvailable), "Driver is not available.");

    public static readonly Error LicenseExpired = Error.For<Driver>(nameof(LicenseExpired), "Driver license is expired.");

    public static readonly Error ExpiryNotInFuture = Error.For<Driver>(nameof(ExpiryNotInFuture), "A renewed license must expire in the future.");

    public static readonly Error VendorNotACarrier = Error.For<Driver>(nameof(VendorNotACarrier), "External drivers must belong to a carrier vendor.");
}

public static class DepartmentErrors
{
    public static readonly Error Inactive = Error.For<Department>(nameof(Inactive), "The department is not active.");
}

public static class EmployeeErrors
{
    public static readonly Error Terminated = Error.For<Employee>(nameof(Terminated), "Employee is terminated.");
}
