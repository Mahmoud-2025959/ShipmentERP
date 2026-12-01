using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Domain.Common;

namespace ShipmentERP.Infrastructure.Persistence.Outbox;

/// <summary>
/// Publishes outbox messages to in-process handlers (other modules) after the originating transaction committed.
/// Delivery is at-least-once, so event handlers are written to be idempotent.
/// </summary>
internal sealed class OutboxProcessor : BackgroundService
{
    private const int BatchSize = 20;
    private const int MaxAttempts = 5;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OutboxProcessor> _logger;

    public OutboxProcessor(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<OutboxProcessor> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var processed = await ProcessBatchAsync(stoppingToken);
                if (processed == BatchSize)
                    continue; // more work is waiting
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Outbox batch failed");
            }

            try
            {
                await Task.Delay(PollInterval, _timeProvider, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>Processes one batch. Public for integration tests that need deterministic event delivery.</summary>
    public async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var messages = await db.OutboxMessages
            .AsNoTracking()
            .Where(m => m.ProcessedOnUtc == null && m.Attempts < MaxAttempts)
            .OrderBy(m => m.OccurredOnUtc)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            string? error = null;
            try
            {
                await PublishAsync(message, cancellationToken);
            }
            catch (Exception ex)
            {
                error = ex.ToString();
                _logger.LogError(ex, "Failed to handle outbox message {MessageId} of type {Type}", message.Id, message.Type);
            }

            DateTime? processedOn = error is null ? _timeProvider.GetUtcNow().UtcDateTime : null;
            await db.OutboxMessages
                .Where(m => m.Id == message.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(m => m.Attempts, m => m.Attempts + 1)
                    .SetProperty(m => m.Error, error)
                    .SetProperty(m => m.ProcessedOnUtc, processedOn),
                    cancellationToken);
        }

        return messages.Count;
    }

    private async Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var eventType = Type.GetType(message.Type)
            ?? throw new InvalidOperationException($"Unknown event type '{message.Type}'.");

        var domainEvent = (IDomainEvent)(JsonSerializer.Deserialize(message.Content, eventType)
            ?? throw new InvalidOperationException($"Could not deserialize outbox message {message.Id}."));

        var notificationType = typeof(DomainEventNotification<>).MakeGenericType(eventType);
        var notification = Activator.CreateInstance(notificationType, domainEvent)!;

        // Every message gets its own scope (own DbContext): a failing handler cannot leave half-saved changes behind.
        using var handlerScope = _scopeFactory.CreateScope();
        var publisher = handlerScope.ServiceProvider.GetRequiredService<IPublisher>();
        await publisher.Publish(notification, cancellationToken);
    }
}
