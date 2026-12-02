using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using ShipmentERP.Application.Notifications;
using ShipmentERP.Infrastructure.Configuration;

namespace ShipmentERP.Infrastructure.Integrations;

/// <summary>Real e-mail adapter over SMTP. Selected with Integrations:Email:Provider = Smtp.</summary>
internal sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;

    public SmtpEmailSender(IOptions<EmailOptions> options)
    {
        _options = options.Value;
        if (string.IsNullOrWhiteSpace(_options.Host))
            throw new InvalidOperationException(ConfigurationErrors.MissingValue(EmailOptions.SectionName, nameof(EmailOptions.Host)));
        if (string.IsNullOrWhiteSpace(_options.FromAddress))
            throw new InvalidOperationException(ConfigurationErrors.MissingValue(EmailOptions.SectionName, nameof(EmailOptions.FromAddress)));
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient(_options.Host, _options.Port) { EnableSsl = _options.EnableSsl };
        if (!string.IsNullOrWhiteSpace(_options.UserName))
            client.Credentials = new NetworkCredential(_options.UserName, _options.Password);

        using var mail = new MailMessage(_options.FromAddress!, message.To, message.Subject, message.Body);
        await client.SendMailAsync(mail, cancellationToken);
    }
}
