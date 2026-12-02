namespace ShipmentERP.API.Controllers;

public sealed partial class ShipmentsController
{
    public sealed record AssignRequest(Guid? CarrierVendorId, Guid DriverId, string? VehiclePlate);
}
