using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;
using ShipmentERP.Application.Reporting;

namespace ShipmentERP.Infrastructure.Reporting;

internal static class ReportingSetup
{
    /// <summary>Report renderers behind <see cref="IReportExporter"/>; the application picks one by format.</summary>
    public static IServiceCollection AddReportExporters(this IServiceCollection services)
    {
        // QuestPDF is free for companies under its community-licence revenue threshold; a commercial key goes here otherwise.
        QuestPDF.Settings.License = LicenseType.Community;

        services.AddSingleton<IReportExporter, ExcelReportExporter>();
        services.AddSingleton<IReportExporter, PdfReportExporter>();
        return services;
    }
}
