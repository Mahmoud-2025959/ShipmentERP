using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Notifications.EventHandlers;

/// <summary>Users who can decide a new approval request (by role and department) are told it is waiting.</summary>
internal sealed class NotifyApproversWhenApprovalRequested : INotificationHandler<DomainEventNotification<ApprovalRequested>>
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationRecipients _recipients;
    private readonly INotificationQueue _queue;

    public NotifyApproversWhenApprovalRequested(IApplicationDbContext db, INotificationRecipients recipients, INotificationQueue queue)
    {
        _db = db;
        _recipients = recipients;
        _queue = queue;
    }

    public async Task Handle(DomainEventNotification<ApprovalRequested> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        var departmentId = await _db.ApprovalRequests
            .Where(a => a.Id == e.ApprovalRequestId)
            .Select(a => a.ApproverDepartmentId)
            .FirstOrDefaultAsync(ct);

        var message = NotificationTexts.ApprovalRequested(e.DocumentType, e.DocumentNumber);
        foreach (var recipient in await _recipients.UserEmailsAsync(e.RequiredRole, departmentId, ct))
            await _queue.EnqueueEmailAsync(NotificationTopic.ApprovalRequested, e.EventId, e.ApprovalRequestId, null, recipient, message, ct);

        await _db.SaveChangesAsync(ct);
    }
}
