namespace ShipmentERP.API.Controllers;

public sealed partial class WarehousesController
{
    public sealed record ReceiptRequest(Guid CustomerId, string Sku, string Description, decimal VolumePerUnitCbm, decimal Quantity, string? Reference);
}
