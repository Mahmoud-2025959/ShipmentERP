using MediatR;

namespace ShipmentERP.Application.Reporting;

/// <summary>
/// Template for a dashboard report: run the dashboard's own query (so the export always equals the screen), then lay
/// its read model out as tables.
/// </summary>
internal abstract class DashboardReportBuilder<TDashboard> : IDashboardReportBuilder
{
    private readonly ISender _sender;
    private readonly IReportFilterDescriber _filters;

    protected DashboardReportBuilder(ISender sender, IReportFilterDescriber filters)
    {
        _sender = sender;
        _filters = filters;
    }

    public abstract DashboardKind Kind { get; }

    public async Task<ReportDocument> BuildAsync(DashboardFilter filter, CancellationToken ct)
    {
        var dashboard = await _sender.Send(CreateQuery(filter), ct);
        return new ReportDocument(
            ReportingTexts.DashboardTitle(Kind), GeneratedAt(dashboard), await _filters.DescribeAsync(filter, ct), Tables(dashboard).ToList());
    }

    protected abstract IRequest<TDashboard> CreateQuery(DashboardFilter filter);

    protected abstract DateTime GeneratedAt(TDashboard dashboard);

    protected abstract IEnumerable<ReportTable> Tables(TDashboard dashboard);
}

internal sealed class ExecutiveReportBuilder : DashboardReportBuilder<ExecutiveDashboardDto>
{
    public ExecutiveReportBuilder(ISender sender, IReportFilterDescriber filters) : base(sender, filters) { }

    public override DashboardKind Kind => DashboardKind.Executive;

    protected override IRequest<ExecutiveDashboardDto> CreateQuery(DashboardFilter filter) => new GetExecutiveDashboardQuery(filter);

    protected override DateTime GeneratedAt(ExecutiveDashboardDto dashboard) => dashboard.GeneratedAtUtc;

    protected override IEnumerable<ReportTable> Tables(ExecutiveDashboardDto d)
    {
        yield return ReportTables.Kpis(nameof(d.Shipments), d.Shipments);
        yield return ReportTables.Kpis(nameof(d.ProfitAndLoss), d.ProfitAndLoss);
        yield return ReportTables.Kpis(nameof(d.Receivables), d.Receivables);
        yield return ReportTables.Kpis(nameof(d.OutstandingPayables), new { d.OutstandingPayables });
        yield return ReportTables.Kpis(nameof(d.Approvals), d.Approvals);
        yield return ReportTables.Rows(nameof(d.Approvals.PendingByType), d.Approvals.PendingByType);
        yield return ReportTables.Kpis(nameof(d.Departments.Sales), d.Departments.Sales);
        yield return ReportTables.Kpis(nameof(d.Departments.Operations), d.Departments.Operations);
        yield return ReportTables.Kpis(nameof(d.Departments.Procurement), d.Departments.Procurement);
        yield return ReportTables.Kpis(nameof(d.Departments.Workforce), d.Departments.Workforce);
    }
}

internal sealed class OperationsReportBuilder : DashboardReportBuilder<OperationsDashboardDto>
{
    public OperationsReportBuilder(ISender sender, IReportFilterDescriber filters) : base(sender, filters) { }

    public override DashboardKind Kind => DashboardKind.Operations;

    protected override IRequest<OperationsDashboardDto> CreateQuery(DashboardFilter filter) => new GetOperationsDashboardQuery(filter);

    protected override DateTime GeneratedAt(OperationsDashboardDto dashboard) => dashboard.GeneratedAtUtc;

    protected override IEnumerable<ReportTable> Tables(OperationsDashboardDto d)
    {
        yield return ReportTables.Rows(nameof(d.ShipmentsByStatus), d.ShipmentsByStatus);
        yield return ReportTables.Kpis(nameof(d.Delivery), d.Delivery);
        yield return ReportTables.Rows(nameof(d.DelayedByCarrier), d.DelayedByCarrier);
        yield return ReportTables.Rows(nameof(d.VolumeByDestination), d.VolumeByDestination);
        yield return ReportTables.Rows(nameof(d.Warehouses), d.Warehouses);
    }
}

internal sealed class FinanceReportBuilder : DashboardReportBuilder<FinanceDashboardDto>
{
    public FinanceReportBuilder(ISender sender, IReportFilterDescriber filters) : base(sender, filters) { }

    public override DashboardKind Kind => DashboardKind.Finance;

    protected override IRequest<FinanceDashboardDto> CreateQuery(DashboardFilter filter) => new GetFinanceDashboardQuery(filter);

    protected override DateTime GeneratedAt(FinanceDashboardDto dashboard) => dashboard.GeneratedAtUtc;

    protected override IEnumerable<ReportTable> Tables(FinanceDashboardDto d)
    {
        yield return ReportTables.Kpis(nameof(d.ProfitAndLoss), d.ProfitAndLoss);
        yield return ReportTables.Rows(nameof(d.ByMonth), d.ByMonth);
        yield return ReportTables.Kpis(nameof(d.Receivables), d.Receivables);
        yield return ReportTables.Rows(nameof(d.RevenueByCustomer), d.RevenueByCustomer);
        yield return ReportTables.Rows(nameof(d.ExpensesByCategory), d.ExpensesByCategory);
    }
}

internal sealed class VendorReportBuilder : DashboardReportBuilder<VendorDashboardDto>
{
    public VendorReportBuilder(ISender sender, IReportFilterDescriber filters) : base(sender, filters) { }

    public override DashboardKind Kind => DashboardKind.Vendors;

    protected override IRequest<VendorDashboardDto> CreateQuery(DashboardFilter filter) => new GetVendorDashboardQuery(filter);

    protected override DateTime GeneratedAt(VendorDashboardDto dashboard) => dashboard.GeneratedAtUtc;

    protected override IEnumerable<ReportTable> Tables(VendorDashboardDto d)
    {
        yield return ReportTables.Rows(nameof(d.Vendors), d.Vendors);
    }
}
