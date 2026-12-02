namespace ShipmentERP.Domain.Shipments;

/// <summary>Default notes written to the tracking history when the user gives none.</summary>
public static class ShipmentTrackingNotes
{
    public const string Assigned = "Carrier and driver assigned";
    public const string Reassigned = "Re-assigned";
    public const string Dispatched = "Dispatched from warehouse";
    public const string InTransit = "In transit";
    public const string OutForDelivery = "Out for delivery";

    public static string CreatedFromOrder(string orderNumber) => $"Created from sales order {orderNumber}";

    public static string Delivered(string receiver) => $"Delivered, received by {receiver}";
}
