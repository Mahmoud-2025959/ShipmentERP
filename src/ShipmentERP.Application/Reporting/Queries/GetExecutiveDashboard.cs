using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Warehousing;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Reporting;

/// <summary>Step 16: management's consolidated view of the company: shipments, money, approvals and department KPIs.</summary>
public sealed record GetExecutiveDashboardQuery(DashboardFilter Filter) : IRequest<ExecutiveDashboardDto>;

internal sealed class GetExecutiveDashboardValidator : AbstractValidator<GetExecutiveDashboardQuery>
{
    public GetExecutiveDashboardValidator() => RuleFor(x => x.Filter).NotNull().SetValidator(new DashboardFilterValidator());
}

internal sealed class GetExecutiveDashboardHandler : IRequestHandler<GetExecutiveDashboardQuery, ExecutiveDashboardDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IFinancialSummaryReader _finance;
    private readonly TimeProvider _timeProvider;

    public GetExecutiveDashboardHandler(IApplicationDbContext db, IFinancialSummaryReader finance, TimeProvider timeProvider)
    {
        _db = db;
        _finance = finance;
        _timeProvider = timeProvider;
    }

    public async Task<ExecutiveDashboardDto> Handle(GetExecutiveDashboardQuery request, CancellationToken ct)
    {
        var filter = request.Filter;
        var today = _timeProvider.UtcToday();
        var shipments = _db.ReportShipments(filter);

        var receivables = await _finance.ReceivablesAsync(filter, today, ct);
        var overdue = receivables.Overdue1To30 + receivables.Overdue31To60 + receivables.OverdueOver60;

        return new ExecutiveDashboardDto(
            _timeProvider.UtcNow(),
            await _finance.BaseCurrencyAsync(ct),
            await ShipmentKpisAsync(shipments, today, ct),
            await _finance.ProfitAndLossAsync(filter, ct),
            new ReceivablesSummaryDto(receivables.Outstanding, overdue, receivables.OpenInvoices),
            await _finance.PayablesAsync(filter, ct),
            await ApprovalsAsync(filter, ct),
            await DepartmentKpisAsync(filter, shipments, ct));
    }

    private static async Task<ShipmentKpisDto> ShipmentKpisAsync(IQueryable<Shipment> shipments, DateOnly today, CancellationToken ct)
    {
        var byStatus = await shipments.GroupBy(s => s.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);
        var delayed = await shipments.Where(ShipmentMetrics.DelayedOn(today)).CountAsync(ct);

        int CountOf(Func<ShipmentStatus, bool> match) => byStatus.Where(x => match(x.Status)).Sum(x => x.Count);

        return new ShipmentKpisDto(
            CountOf(status => status != ShipmentStatus.Cancelled),
            CountOf(status => ShipmentMetrics.InProgressStatuses.Contains(status)),
            CountOf(status => status == ShipmentStatus.Delivered),
            delayed,
            CountOf(status => status == ShipmentStatus.Cancelled));
    }

    private async Task<ApprovalOverviewDto> ApprovalsAsync(DashboardFilter filter, CancellationToken ct)
    {
        var requests = _db.ApprovalRequests.AsNoTracking();
        if (filter.DepartmentId.HasValue) requests = requests.Where(r => r.ApproverDepartmentId == filter.DepartmentId);

        var pending = await requests
            .Where(r => r.Status == ApprovalStatus.Pending)
            .GroupBy(r => r.DocumentType)
            .Select(g => new PendingApprovalsByTypeDto(g.Key, g.Count(), g.Sum(r => r.Amount)))
            .ToListAsync(ct);

        var decided = requests.Where(r => r.DecidedAtUtc.HasValue);
        if (filter.FromUtc.HasValue) decided = decided.Where(r => r.DecidedAtUtc >= filter.FromUtc);
        if (filter.ToUtcExclusive.HasValue) decided = decided.Where(r => r.DecidedAtUtc < filter.ToUtcExclusive);

        return new ApprovalOverviewDto(
            pending.Sum(p => p.Count),
            await decided.CountAsync(r => r.Status == ApprovalStatus.Approved, ct),
            await decided.CountAsync(r => r.Status == ApprovalStatus.Rejected, ct),
            pending);
    }

    private async Task<DepartmentKpisDto> DepartmentKpisAsync(DashboardFilter filter, IQueryable<Shipment> shipments, CancellationToken ct)
    {
        var quotations = _db.Quotations.AsNoTracking().Where(q => q.Status != QuotationStatus.Draft);
        if (filter.FromUtc.HasValue) quotations = quotations.Where(q => q.CreatedAtUtc >= filter.FromUtc);
        if (filter.ToUtcExclusive.HasValue) quotations = quotations.Where(q => q.CreatedAtUtc < filter.ToUtcExclusive);
        if (filter.CustomerId.HasValue) quotations = quotations.Where(q => q.CustomerId == filter.CustomerId);
        var issued = await quotations.CountAsync(ct);
        var converted = await quotations.CountAsync(q => q.Status == QuotationStatus.ConvertedToOrder, ct);

        var deliveries = await shipments.LoadDeliveriesAsync(ct);

        var warehouses = await _db.ToWarehouseDtosAsync(_db.Warehouses.Where(w => w.IsActive), ct);
        var capacity = warehouses.Sum(w => w.CapacityCbm);
        var utilization = capacity == decimal.Zero
            ? decimal.Zero
            : Math.Round(warehouses.Sum(w => w.UsedCbm) / capacity, ReportingDefaults.RateDecimals);

        var procurement = new ProcurementKpisDto(
            await _db.PurchaseRequests.CountAsync(r => r.Status == PurchaseRequestStatus.Open || r.Status == PurchaseRequestStatus.Quoted, ct),
            await _db.PurchaseOrders.CountAsync(o => o.Status == PurchaseOrderStatus.PendingApproval, ct),
            await _db.PurchaseOrders.CountAsync(o => o.Status == PurchaseOrderStatus.Approved, ct));

        var workforce = new WorkforceKpisDto(
            await _db.Employees.CountAsync(e => e.Status == EmploymentStatus.Active, ct),
            await _db.Employees.CountAsync(e => e.Status == EmploymentStatus.OnLeave, ct),
            await _db.Drivers.CountAsync(d => d.IsAvailable, ct));

        return new DepartmentKpisDto(
            new SalesKpisDto(issued, converted, ReportingDefaults.Rate(converted, issued)),
            deliveries.Summarize(),
            utilization,
            procurement,
            workforce);
    }
}
