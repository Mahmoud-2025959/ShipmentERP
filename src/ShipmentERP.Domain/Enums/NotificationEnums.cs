namespace ShipmentERP.Domain.Enums;

public enum NotificationChannel
{
    Email = 1
}

public enum NotificationStatus
{
    Pending = 1,
    Sent = 2,
    Failed = 3
}

/// <summary>Why a notification was sent; links it to the business event that caused it.</summary>
public enum NotificationTopic
{
    ShipmentStatusChanged = 1,
    ShipmentDelivered = 2,
    ShipmentDelayed = 3,
    ApprovalRequested = 4,
    CustomerInvoiceIssued = 5
}
