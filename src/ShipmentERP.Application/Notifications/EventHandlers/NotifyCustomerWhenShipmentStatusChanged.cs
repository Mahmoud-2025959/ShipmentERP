using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Notifications.EventHandlers;

/// <summary>Step 12: the customer is told when the shipment leaves, travels and goes out for delivery.</summary>
internal sealed class NotifyCustomerWhenShipmentStatusChanged : INotificationHandler<DomainEventNotification<ShipmentStatusChanged>>
{
    /// <summary>Statuses the customer hears about here; delay and delivery have their own messages.</summary>
    private static readonly ShipmentStatus[] CustomerVisible =
    {
        ShipmentStatus.Dispatched, ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery
    };

    private readonly IApplicationDbContext _db;
    private readonly INotificationRecipients _recipients;
    private readonly INotificationQueue _queue;

    public NotifyCustomerWhenShipmentStatusChanged(IApplicationDbContext db, INotificationRecipients recipients, INotificationQueue queue)
    {
        _db = db;
        _recipients = recipients;
        _queue = queue;
    }

    public async Task Handle(DomainEventNotification<ShipmentStatusChanged> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        if (!CustomerVisible.Contains(e.To)) return;

        var recipient = await _recipients.CustomerEmailAsync(e.CustomerId, ct);
        if (recipient is null) return;

        await _queue.EnqueueEmailAsync(
            NotificationTopic.ShipmentStatusChanged, e.EventId, e.ShipmentId, e.CustomerId, recipient,
            NotificationTexts.ShipmentStatusChanged(e.Number, e.To, e.Location), ct);
        await _db.SaveChangesAsync(ct);
    }
}
