namespace ShipmentERP.API.Controllers;

public sealed partial class ShipmentsController
{
    public sealed record DeliveryRequest(string ReceivedByName, string? ProofOfDeliveryReference, string? Location);
}
