using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Notifications;

public static class NotificationFields
{
    public static readonly Field SourceEventId = Field.Of<Notification>(nameof(Notification.SourceEventId));
    public static readonly TextField Recipient = TextField.Of<Notification>(nameof(Notification.Recipient), FieldLengths.Email);
    public static readonly TextField Subject = TextField.Of<Notification>(nameof(Notification.Subject), FieldLengths.Name);
    public static readonly TextField Body = TextField.Of<Notification>(nameof(Notification.Body), FieldLengths.MessageBody);
    public static readonly TextField LastError = TextField.Of<Notification>(nameof(Notification.LastError), FieldLengths.LongText);
}
