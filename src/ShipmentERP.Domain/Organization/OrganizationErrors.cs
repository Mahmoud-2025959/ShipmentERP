using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Organization;

public static class DriverErrors
{
    public static readonly Error NotAvailable = Error.For<Driver>(nameof(NotAvailable), "Driver is not available.");

    public static readonly Error LicenseExpired = Error.For<Driver>(nameof(LicenseExpired), "Driver license is expired.");
}

public static class EmployeeErrors
{
    public static readonly Error Terminated = Error.For<Employee>(nameof(Terminated), "Employee is terminated.");
}
