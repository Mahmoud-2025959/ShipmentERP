using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Notifications;

namespace ShipmentERP.Infrastructure.Notifications;

/// <summary>Background loop that hands pending notifications to <see cref="INotificationDispatcher"/>.</summary>
internal sealed class NotificationDispatchWorker : BackgroundService
{
    private const int BatchSize = 20;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<NotificationDispatchWorker> _logger;

    public NotificationDispatchWorker(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, ILogger<NotificationDispatchWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var sent = 0;
            try
            {
                using var scope = _scopeFactory.CreateScope();
                sent = await scope.ServiceProvider.GetRequiredService<INotificationDispatcher>().DispatchAsync(BatchSize, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Notification dispatch failed");
            }

            if (sent == BatchSize) continue; // more work is waiting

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
}
