using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Reporting;

namespace ShipmentERP.API.Controllers;

/// <summary>
/// BI: four dashboards computed live from the transactional tables (aggregate SQL, no copies), drill-down to the
/// shipments behind a figure, and Excel/PDF export of exactly what the dashboard shows.
/// </summary>
public sealed class DashboardsController : ApiControllerBase
{
    [HttpGet(ApiRoutes.ExecutiveDashboard)]
    [Authorize(Policy = Permissions.DashboardExecutive)]
    public Task<ExecutiveDashboardDto> Executive([FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Sender.Send(new GetExecutiveDashboardQuery(filter), ct);

    [HttpGet(ApiRoutes.OperationsDashboard)]
    [Authorize(Policy = Permissions.ReportsRead)]
    public Task<OperationsDashboardDto> Operations([FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Sender.Send(new GetOperationsDashboardQuery(filter), ct);

    [HttpGet(ApiRoutes.FinanceDashboard)]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<FinanceDashboardDto> Finance([FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Sender.Send(new GetFinanceDashboardQuery(filter), ct);

    [HttpGet(ApiRoutes.VendorDashboard)]
    [Authorize(Policy = Permissions.ReportsRead)]
    public Task<VendorDashboardDto> Vendors([FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Sender.Send(new GetVendorDashboardQuery(filter), ct);

    /// <summary>Drill-down: the shipments behind a figure (same filter, so the list adds up to the number).</summary>
    [HttpGet(ApiRoutes.DashboardShipments)]
    [Authorize(Policy = Permissions.ReportsRead)]
    public Task<PagedResult<DashboardShipmentDto>> Shipments(
        [FromQuery] DashboardFilter filter, [FromQuery] ShipmentMetric metric = ShipmentMetric.All,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Sender.Send(new GetDashboardShipmentsQuery(filter, metric, page, pageSize), ct);

    [HttpGet(ApiRoutes.ExecutiveDashboardExport)]
    [Authorize(Policy = Permissions.DashboardExecutive)]
    public Task<IActionResult> ExportExecutive([FromQuery] ReportFormat format, [FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Export(DashboardKind.Executive, format, filter, ct);

    [HttpGet(ApiRoutes.OperationsDashboardExport)]
    [Authorize(Policy = Permissions.ReportsRead)]
    public Task<IActionResult> ExportOperations([FromQuery] ReportFormat format, [FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Export(DashboardKind.Operations, format, filter, ct);

    [HttpGet(ApiRoutes.FinanceDashboardExport)]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<IActionResult> ExportFinance([FromQuery] ReportFormat format, [FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Export(DashboardKind.Finance, format, filter, ct);

    [HttpGet(ApiRoutes.VendorDashboardExport)]
    [Authorize(Policy = Permissions.ReportsRead)]
    public Task<IActionResult> ExportVendors([FromQuery] ReportFormat format, [FromQuery] DashboardFilter filter, CancellationToken ct) =>
        Export(DashboardKind.Vendors, format, filter, ct);

    private async Task<IActionResult> Export(DashboardKind kind, ReportFormat format, DashboardFilter filter, CancellationToken ct)
    {
        var file = await Sender.Send(new ExportDashboardQuery(kind, format, filter), ct);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
