using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common.Behaviors;
using ShipmentERP.Application.Customers;
using ShipmentERP.Application.Sales;
using ShipmentERP.Application.Shipments;
using ShipmentERP.Application.Vendors;
using ShipmentERP.Application.Procurement;
using ShipmentERP.Application.Finance;
using ShipmentERP.Application.Notifications;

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
        services.AddScoped<IApproverAuthorization, ApproverAuthorization>();

        // Aggregate loaders shared by the command handlers of each module.
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IQuotationRepository, QuotationRepository>();
        services.AddScoped<IShipmentRepository, ShipmentRepository>();
        services.AddScoped<IDriverAvailability, DriverAvailability>();
        services.AddScoped<IVendorRepository, VendorRepository>();
        services.AddScoped<IPurchaseRequestRepository, PurchaseRequestRepository>();
        services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
        services.AddScoped<ICustomerInvoiceRepository, CustomerInvoiceRepository>();
        services.AddScoped<IVendorInvoiceRepository, VendorInvoiceRepository>();
        services.AddScoped<IShipmentProfitabilityCalculator, ShipmentProfitabilityCalculator>();

        // Notifications
        services.AddScoped<INotificationRecipients, NotificationRecipients>();
        services.AddScoped<INotificationQueue, NotificationQueue>();
        services.AddScoped<INotificationDispatcher, NotificationDispatcher>();

        // Cross-module port: Operations asks Procurement whether a carrier is ordered for a shipment.
        services.AddScoped<ICarrierPurchaseVerifier, CarrierPurchaseVerifier>();

        return services;
    }
}
