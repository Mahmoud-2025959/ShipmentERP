using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Notifications;

/// <summary>
/// A message to a customer or user, created from a business event and sent later by a dispatcher.
/// Keeping it as a record gives a communication history and lets failed sends be retried.
/// </summary>
public sealed class Notification : AuditableEntity
{
    public const int MaxAttempts = 5;

    public NotificationChannel Channel { get; private set; }
    public NotificationTopic Topic { get; private set; }
    public Guid SourceEventId { get; private set; }
    public Guid RelatedEntityId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string Recipient { get; private set; } = default!;
    public string Subject { get; private set; } = default!;
    public string Body { get; private set; } = default!;
    public NotificationStatus Status { get; private set; }
    public int Attempts { get; private set; }
    public DateTime? SentAtUtc { get; private set; }
    public string? LastError { get; private set; }

    private Notification() { }

    public static Notification Email(
        NotificationTopic topic, Guid sourceEventId, Guid relatedEntityId, Guid? customerId, string recipient, string subject, string body) =>
        new()
        {
            Channel = NotificationChannel.Email,
            Topic = topic,
            SourceEventId = Guard.NotEmpty(sourceEventId, NotificationFields.SourceEventId),
            RelatedEntityId = relatedEntityId,
            CustomerId = customerId,
            Recipient = Guard.NotEmpty(recipient, NotificationFields.Recipient).ToLowerInvariant(),
            Subject = Guard.NotEmpty(subject, NotificationFields.Subject),
            Body = Guard.NotEmpty(body, NotificationFields.Body),
            Status = NotificationStatus.Pending
        };

    public bool CanRetry => Status != NotificationStatus.Sent && Attempts < MaxAttempts;

    public void MarkSent(DateTime nowUtc)
    {
        Attempts++;
        Status = NotificationStatus.Sent;
        SentAtUtc = nowUtc;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        Attempts++;
        Status = NotificationStatus.Failed;
        LastError = Guard.NotEmpty(Truncate(error), NotificationFields.LastError);
    }

    private static string Truncate(string text) =>
        text.Length <= NotificationFields.LastError.MaxLength ? text : text[..NotificationFields.LastError.MaxLength];
}
