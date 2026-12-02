using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Notifications;

namespace ShipmentERP.Application.Notifications;

/// <summary>
/// Adds notifications for later sending. Idempotent per (source event, recipient), because the outbox
/// may deliver the same business event more than once.
/// </summary>
public interface INotificationQueue
{
    Task EnqueueEmailAsync(
        NotificationTopic topic, Guid sourceEventId, Guid relatedEntityId, Guid? customerId, string recipient,
        NotificationMessage message, CancellationToken cancellationToken);
}

internal sealed class NotificationQueue : INotificationQueue
{
    private readonly IApplicationDbContext _db;

    public NotificationQueue(IApplicationDbContext db) => _db = db;

    public async Task EnqueueEmailAsync(
        NotificationTopic topic, Guid sourceEventId, Guid relatedEntityId, Guid? customerId, string recipient,
        NotificationMessage message, CancellationToken cancellationToken)
    {
        var normalized = recipient.Trim().ToLowerInvariant();
        if (await _db.Notifications.AnyAsync(n => n.SourceEventId == sourceEventId && n.Recipient == normalized, cancellationToken))
            return;

        _db.Notifications.Add(Notification.Email(topic, sourceEventId, relatedEntityId, customerId, normalized, message.Subject, message.Body));
    }
}
