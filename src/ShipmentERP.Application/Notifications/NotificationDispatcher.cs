using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Notifications;

namespace ShipmentERP.Application.Notifications;

/// <summary>Sends pending notifications through the configured provider and records the result.</summary>
public interface INotificationDispatcher
{
    /// <summary>Sends up to <paramref name="batchSize"/> notifications; returns how many were attempted.</summary>
    Task<int> DispatchAsync(int batchSize, CancellationToken cancellationToken);
}

internal sealed class NotificationDispatcher : INotificationDispatcher
{
    private static readonly NotificationStatus[] Sendable = { NotificationStatus.Pending, NotificationStatus.Failed };

    private readonly IApplicationDbContext _db;
    private readonly IEmailSender _email;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<NotificationDispatcher> _logger;

    public NotificationDispatcher(IApplicationDbContext db, IEmailSender email, TimeProvider timeProvider, ILogger<NotificationDispatcher> logger)
    {
        _db = db;
        _email = email;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<int> DispatchAsync(int batchSize, CancellationToken cancellationToken)
    {
        var batch = await _db.Notifications
            .Where(n => Sendable.Contains(n.Status) && n.Attempts < Notification.MaxAttempts)
            .OrderBy(n => n.CreatedAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        foreach (var notification in batch)
        {
            try
            {
                await _email.SendAsync(new EmailMessage(notification.Recipient, notification.Subject, notification.Body), cancellationToken);
                notification.MarkSent(_timeProvider.UtcNow());
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Sending notification {NotificationId} to {Recipient} failed", notification.Id, notification.Recipient);
                notification.MarkFailed(ex.Message);
            }
        }

        if (batch.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);
        return batch.Count;
    }
}
