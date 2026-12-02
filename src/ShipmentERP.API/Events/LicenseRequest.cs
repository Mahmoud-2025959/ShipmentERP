namespace ShipmentERP.API.Controllers;

public sealed partial class DriversController
{
    public sealed record LicenseRequest(string LicenseNumber, DateOnly LicenseExpiry);
}
