using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Infrastructure.Identity;
using ShipmentERP.Infrastructure.Persistence;
using ShipmentERP.Infrastructure.Persistence.Interceptors;
using ShipmentERP.Infrastructure.Persistence.Outbox;
using ShipmentERP.Infrastructure.Persistence.Seed;
using ShipmentERP.Infrastructure.Services;
using ShipmentERP.Infrastructure.Configuration;
using ShipmentERP.Infrastructure.Integrations;
using ShipmentERP.Infrastructure.Reporting;
using ShipmentERP.Application.Attendance;

namespace ShipmentERP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringNames.Default)
            ?? throw new InvalidOperationException(ConfigurationErrors.MissingConnectionString(ConnectionStringNames.Default));

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AuditAndOutboxInterceptor>();

        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                sql.MigrationsHistoryTable(Tables.MigrationsHistory, Schemas.Default);
            });
            options.AddInterceptors(sp.GetRequiredService<AuditAndOutboxInterceptor>());
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IDocumentNumberGenerator, DocumentNumberGenerator>();
        services.AddScoped<DbInitializer>();
        services.AddScoped<DemoHistorySeeder>();
        services.AddScoped<AgreementsSeeder>();
        services.Configure<WorkScheduleOptions>(configuration.GetSection(WorkScheduleOptions.SectionName));
        services.AddSingleton<IWorkSchedule, WorkSchedule>();

        // Identity & JWT
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        services.AddScoped<IIdentityService, IdentityService>();

        // Business events
        services.AddSingleton<OutboxProcessor>();
        services.AddHostedService(sp => sp.GetRequiredService<OutboxProcessor>());

        // External providers (e-mail, carrier rates) behind application ports
        services.AddIntegrations(configuration);
        services.AddReportExporters();

        return services;
    }
}
