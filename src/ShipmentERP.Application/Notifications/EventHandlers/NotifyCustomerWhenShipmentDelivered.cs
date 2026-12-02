using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Notifications.EventHandlers;

/// <summary>Step 13: the customer receives a delivery confirmation.</summary>
internal sealed class NotifyCustomerWhenShipmentDelivered : INotificationHandler<DomainEventNotification<ShipmentDelivered>>
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationRecipients _recipients;
    private readonly INotificationQueue _queue;

    public NotifyCustomerWhenShipmentDelivered(IApplicationDbContext db, INotificationRecipients recipients, INotificationQueue queue)
    {
        _db = db;
        _recipients = recipients;
        _queue = queue;
    }

    public async Task Handle(DomainEventNotification<ShipmentDelivered> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        var recipient = await _recipients.CustomerEmailAsync(e.CustomerId, ct);
        if (recipient is null) return;

        await _queue.EnqueueEmailAsync(
            NotificationTopic.ShipmentDelivered, e.EventId, e.ShipmentId, e.CustomerId, recipient,
            NotificationTexts.ShipmentDelivered(e.Number, e.DeliveredAtUtc), ct);
        await _db.SaveChangesAsync(ct);
    }
}
