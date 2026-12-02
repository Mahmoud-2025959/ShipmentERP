namespace ShipmentERP.API.Controllers;

public sealed partial class ShipmentsController
{
    public sealed record DispatchRequest(Guid WarehouseId, string? Location);
}
