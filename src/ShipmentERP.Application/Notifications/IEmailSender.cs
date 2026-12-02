namespace ShipmentERP.Application.Notifications;

public sealed record EmailMessage(string To, string Subject, string Body);

/// <summary>
/// Port for the e-mail provider. Business code never talks to SMTP or a provider SDK directly;
/// Infrastructure supplies a mock (development) or SMTP (production) adapter selected by configuration.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
