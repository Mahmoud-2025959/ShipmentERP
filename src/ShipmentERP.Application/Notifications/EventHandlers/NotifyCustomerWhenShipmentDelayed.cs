using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Notifications.EventHandlers;

/// <summary>ERP-13: the customer is told about a delay and the new planned delivery date.</summary>
internal sealed class NotifyCustomerWhenShipmentDelayed : INotificationHandler<DomainEventNotification<ShipmentDelayed>>
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationRecipients _recipients;
    private readonly INotificationQueue _queue;

    public NotifyCustomerWhenShipmentDelayed(IApplicationDbContext db, INotificationRecipients recipients, INotificationQueue queue)
    {
        _db = db;
        _recipients = recipients;
        _queue = queue;
    }

    public async Task Handle(DomainEventNotification<ShipmentDelayed> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        var customerId = await _db.Shipments.Where(s => s.Id == e.ShipmentId).Select(s => (Guid?)s.CustomerId).FirstOrDefaultAsync(ct);
        if (customerId is null) return;

        var recipient = await _recipients.CustomerEmailAsync(customerId.Value, ct);
        if (recipient is null) return;

        await _queue.EnqueueEmailAsync(
            NotificationTopic.ShipmentDelayed, e.EventId, e.ShipmentId, customerId, recipient,
            NotificationTexts.ShipmentDelayed(e.Number, e.Reason, e.PlannedDeliveryDate), ct);
        await _db.SaveChangesAsync(ct);
    }
}
