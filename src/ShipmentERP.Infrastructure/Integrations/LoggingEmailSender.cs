using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Notifications;

namespace ShipmentERP.Infrastructure.Integrations;

/// <summary>Mock e-mail adapter: same interface as the real one, but only logs the message.</summary>
internal sealed class LoggingEmailSender : IEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;

    public LoggingEmailSender(ILogger<LoggingEmailSender> logger) => _logger = logger;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        _logger.LogInformation("[mock e-mail] To: {To} | Subject: {Subject} | {Body}", message.To, message.Subject, message.Body);
        return Task.CompletedTask;
    }
}
