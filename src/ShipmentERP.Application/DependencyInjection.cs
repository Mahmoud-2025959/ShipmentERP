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
using ShipmentERP.Application.Warehousing;
using ShipmentERP.Application.Reporting;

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

        // Warehouse & Inventory
        services.AddScoped<IInventoryItemRepository, InventoryItemRepository>();
        services.AddScoped<IWarehouseCapacity, WarehouseCapacity>();
        services.AddScoped<IWarehouseDirectory, WarehouseDirectory>();

        // BI & reporting: one builder per dashboard (new dashboard = new builder, export unchanged)
        services.AddScoped<IFinancialSummaryReader, FinancialSummaryReader>();
        services.AddScoped<IReportFilterDescriber, ReportFilterDescriber>();
        services.AddScoped<IDashboardReportBuilder, ExecutiveReportBuilder>();
        services.AddScoped<IDashboardReportBuilder, OperationsReportBuilder>();
        services.AddScoped<IDashboardReportBuilder, FinanceReportBuilder>();
        services.AddScoped<IDashboardReportBuilder, VendorReportBuilder>();

        // Vendor contracts price carrier quotations (port owned by Procurement)
        services.AddScoped<ICarrierContractRates, CarrierContractRates>();

        // Cross-module port: Operations asks Procurement whether a carrier is ordered for a shipment.
        services.AddScoped<ICarrierPurchaseVerifier, CarrierPurchaseVerifier>();

        return services;
    }
}
