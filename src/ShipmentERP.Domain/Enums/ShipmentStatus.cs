namespace ShipmentERP.Domain.Enums;

public enum ShipmentStatus
{
    Created = 1,
    AwaitingCarrier = 2,
    Scheduled = 3,
    Dispatched = 4,
    InTransit = 5,
    Delayed = 6,
    OutForDelivery = 7,
    Delivered = 8,
    Cancelled = 9
}
