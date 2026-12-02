namespace ShipmentERP.API.Controllers;

public sealed partial class ShipmentsController
{
    public sealed record DelayRequest(string Reason, string? Location, DateOnly? NewPlannedDeliveryDate);
}
