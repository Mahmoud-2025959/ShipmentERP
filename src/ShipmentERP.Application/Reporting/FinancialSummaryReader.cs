using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Finance;

namespace ShipmentERP.Application.Reporting;

/// <summary>Company-level financial figures read with aggregate queries (sums in SQL, never row by row).</summary>
public interface IFinancialSummaryReader
{
    Task<string> BaseCurrencyAsync(CancellationToken cancellationToken);

    Task<ProfitAndLossDto> ProfitAndLossAsync(DashboardFilter filter, CancellationToken cancellationToken);

    /// <summary>Open customer invoices as of today (the period does not apply: a receivable is open until paid).</summary>
    Task<ReceivablesAgingDto> ReceivablesAsync(DashboardFilter filter, DateOnly today, CancellationToken cancellationToken);

    /// <summary>Approved, not fully paid vendor invoices as of today.</summary>
    Task<decimal> PayablesAsync(DashboardFilter filter, CancellationToken cancellationToken);
}

internal sealed class FinancialSummaryReader : IFinancialSummaryReader
{
    private const int FirstOverdueBucketDays = 30;
    private const int SecondOverdueBucketDays = 60;
    private const int SingleGroup = 1;

    private readonly IApplicationDbContext _db;

    public FinancialSummaryReader(IApplicationDbContext db) => _db = db;

    public async Task<string> BaseCurrencyAsync(CancellationToken ct) =>
        await _db.Companies.AsNoTracking().OrderBy(c => c.CreatedAtUtc).Select(c => c.BaseCurrency).FirstOrDefaultAsync(ct)
        ?? string.Empty;

    public async Task<ProfitAndLossDto> ProfitAndLossAsync(DashboardFilter filter, CancellationToken ct)
    {
        var revenue = await _db.ReportCustomerInvoices(filter).SumAsync(i => (decimal?)i.Subtotal, ct) ?? decimal.Zero;
        var carrierCosts = await _db.ReportVendorCosts(filter).SumAsync(i => (decimal?)i.Total, ct) ?? decimal.Zero;
        var accrued = await _db.ReportAccruedOrders(filter).SumAsync(o => (decimal?)o.Amount, ct) ?? decimal.Zero;
        var expenses = await _db.ReportExpenses(filter).SumAsync(e => (decimal?)e.Amount, ct) ?? decimal.Zero;

        // The same rule that prices a single shipment prices the whole company.
        var result = new ShipmentProfitability(
            revenue, RevenueIsInvoiced: true, CarrierCost: carrierCosts + accrued, CarrierCostIsEstimated: accrued > decimal.Zero, Expenses: expenses);

        return new ProfitAndLossDto(
            revenue, carrierCosts, accrued, expenses, result.TotalCost, result.Profit, result.Margin, result.IsEstimate);
    }

    public async Task<ReceivablesAgingDto> ReceivablesAsync(DashboardFilter filter, DateOnly today, CancellationToken ct)
    {
        var firstBucket = today.AddDays(-FirstOverdueBucketDays);
        var secondBucket = today.AddDays(-SecondOverdueBucketDays);

        var aging = await _db.ReportCustomerInvoices(filter, applyPeriod: false)
            .Where(i => CustomerInvoice.ReceivableStatuses.Contains(i.Status))
            .GroupBy(_ => SingleGroup)
            .Select(g => new
            {
                Count = g.Count(),
                Current = g.Sum(i => i.DueDate >= today ? i.Total - i.AmountPaid : decimal.Zero),
                Overdue1To30 = g.Sum(i => i.DueDate < today && i.DueDate >= firstBucket ? i.Total - i.AmountPaid : decimal.Zero),
                Overdue31To60 = g.Sum(i => i.DueDate < firstBucket && i.DueDate >= secondBucket ? i.Total - i.AmountPaid : decimal.Zero),
                OverdueOver60 = g.Sum(i => i.DueDate < secondBucket ? i.Total - i.AmountPaid : decimal.Zero)
            })
            .FirstOrDefaultAsync(ct);

        if (aging is null)
            return new ReceivablesAgingDto(decimal.Zero, decimal.Zero, decimal.Zero, decimal.Zero, decimal.Zero, default);

        var outstanding = aging.Current + aging.Overdue1To30 + aging.Overdue31To60 + aging.OverdueOver60;
        return new ReceivablesAgingDto(outstanding, aging.Current, aging.Overdue1To30, aging.Overdue31To60, aging.OverdueOver60, aging.Count);
    }

    public async Task<decimal> PayablesAsync(DashboardFilter filter, CancellationToken ct) =>
        await _db.ReportVendorCosts(filter, applyPeriod: false)
            .Where(i => VendorInvoice.PayableStatuses.Contains(i.Status))
            .SumAsync(i => (decimal?)(i.Total - i.AmountPaid), ct) ?? decimal.Zero;
}
