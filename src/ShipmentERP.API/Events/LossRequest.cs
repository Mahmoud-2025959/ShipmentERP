using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Controllers;

public sealed partial class InventoryItemsController
{
    public sealed record LossRequest(InventoryMovementType Type, decimal Quantity, string Reason);
}
