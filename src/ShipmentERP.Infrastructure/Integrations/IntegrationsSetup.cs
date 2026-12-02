using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShipmentERP.Application.Notifications;
using ShipmentERP.Application.Procurement;
using ShipmentERP.Infrastructure.Notifications;

namespace ShipmentERP.Infrastructure.Integrations;

/// <summary>Chooses the external-provider adapters from configuration; business code only sees the ports.</summary>
internal static class IntegrationsSetup
{
    public static IServiceCollection AddIntegrations(this IServiceCollection services, IConfiguration configuration)
    {
        var emailSection = configuration.GetSection(EmailOptions.SectionName);
        services.Configure<EmailOptions>(emailSection);
        var email = emailSection.Get<EmailOptions>() ?? new EmailOptions();

        if (email.Provider == EmailProvider.Smtp)
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        else
            services.AddScoped<IEmailSender, LoggingEmailSender>();

        services.AddScoped<ICarrierGateway, MockCarrierGateway>();
        services.AddHostedService<NotificationDispatchWorker>();
        return services;
    }
}
