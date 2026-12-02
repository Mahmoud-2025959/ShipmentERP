using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Notifications.EventHandlers;

/// <summary>The customer receives the invoice notice with amount and due date.</summary>
internal sealed class NotifyCustomerWhenInvoiceIssued : INotificationHandler<DomainEventNotification<CustomerInvoiceIssued>>
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationRecipients _recipients;
    private readonly INotificationQueue _queue;

    public NotifyCustomerWhenInvoiceIssued(IApplicationDbContext db, INotificationRecipients recipients, INotificationQueue queue)
    {
        _db = db;
        _recipients = recipients;
        _queue = queue;
    }

    public async Task Handle(DomainEventNotification<CustomerInvoiceIssued> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        var recipient = await _recipients.CustomerEmailAsync(e.CustomerId, ct);
        if (recipient is null) return;

        await _queue.EnqueueEmailAsync(
            NotificationTopic.CustomerInvoiceIssued, e.EventId, e.CustomerInvoiceId, e.CustomerId, recipient,
            NotificationTexts.CustomerInvoiceIssued(e.Number, e.Total, e.Currency, e.DueDate), ct);
        await _db.SaveChangesAsync(ct);
    }
}
