using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Controllers;

public sealed partial class ShipmentsController
{
    public sealed record StatusRequest(ShipmentStatus Status, string? Location, string? Note);
}
