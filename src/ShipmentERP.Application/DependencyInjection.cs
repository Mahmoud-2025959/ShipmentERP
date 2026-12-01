using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common.Behaviors;

namespace ShipmentERP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        services.AddScoped<IApprovalWorkflow, ApprovalWorkflow>();

        return services;
    }
}
