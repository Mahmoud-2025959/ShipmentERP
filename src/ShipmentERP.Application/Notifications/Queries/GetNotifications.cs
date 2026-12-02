using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Notifications;

public sealed record NotificationDto(
    Guid Id, NotificationChannel Channel, NotificationTopic Topic, Guid RelatedEntityId, Guid? CustomerId, string Recipient,
    string Subject, string Body, NotificationStatus Status, int Attempts, DateTime CreatedAtUtc, DateTime? SentAtUtc, string? LastError);

/// <summary>Notification log; filtered by customer it is the customer communication history.</summary>
public sealed record GetNotificationsQuery(
    Guid? CustomerId, Guid? RelatedEntityId, NotificationStatus? Status, NotificationTopic? Topic, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<NotificationDto>>;

internal sealed class GetNotificationsHandler : IRequestHandler<GetNotificationsQuery, PagedResult<NotificationDto>>
{
    private readonly IApplicationDbContext _db;

    public GetNotificationsHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<NotificationDto>> Handle(GetNotificationsQuery request, CancellationToken ct)
    {
        var notifications = _db.Notifications.AsNoTracking();
        if (request.CustomerId.HasValue) notifications = notifications.Where(n => n.CustomerId == request.CustomerId);
        if (request.RelatedEntityId.HasValue) notifications = notifications.Where(n => n.RelatedEntityId == request.RelatedEntityId);
        if (request.Status.HasValue) notifications = notifications.Where(n => n.Status == request.Status);
        if (request.Topic.HasValue) notifications = notifications.Where(n => n.Topic == request.Topic);

        return notifications
            .OrderByDescending(n => n.CreatedAtUtc)
            .Select(n => new NotificationDto(
                n.Id, n.Channel, n.Topic, n.RelatedEntityId, n.CustomerId, n.Recipient, n.Subject, n.Body, n.Status, n.Attempts,
                n.CreatedAtUtc, n.SentAtUtc, n.LastError))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
