namespace ShipmentERP.Infrastructure.Integrations;

public enum EmailProvider
{
    /// <summary>Writes e-mails to the log only (development, demos, tests).</summary>
    Mock = 1,
    /// <summary>Sends real e-mails through an SMTP server.</summary>
    Smtp = 2
}

/// <summary>The "Integrations:Email" configuration section.</summary>
public sealed class EmailOptions
{
    public const string SectionName = "Integrations:Email";

    public EmailProvider Provider { get; set; } = EmailProvider.Mock;
    public string? Host { get; set; }
    public int Port { get; set; }
    public bool EnableSsl { get; set; }
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string? FromAddress { get; set; }
}
