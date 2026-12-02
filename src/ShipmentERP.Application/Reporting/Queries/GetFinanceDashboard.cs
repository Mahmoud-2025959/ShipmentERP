using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;

namespace ShipmentERP.Application.Reporting;

/// <summary>Finance: profit and loss, revenue and expenses by month, receivables aging, payables, revenue by customer.</summary>
public sealed record GetFinanceDashboardQuery(DashboardFilter Filter) : IRequest<FinanceDashboardDto>;

internal sealed class GetFinanceDashboardValidator : AbstractValidator<GetFinanceDashboardQuery>
{
    public GetFinanceDashboardValidator() => RuleFor(x => x.Filter).NotNull().SetValidator(new DashboardFilterValidator());
}

internal sealed class GetFinanceDashboardHandler : IRequestHandler<GetFinanceDashboardQuery, FinanceDashboardDto>
{
    private sealed record MonthAmount(int Year, int Month, decimal Amount);

    private readonly IApplicationDbContext _db;
    private readonly IFinancialSummaryReader _finance;
    private readonly TimeProvider _timeProvider;

    public GetFinanceDashboardHandler(IApplicationDbContext db, IFinancialSummaryReader finance, TimeProvider timeProvider)
    {
        _db = db;
        _finance = finance;
        _timeProvider = timeProvider;
    }

    public async Task<FinanceDashboardDto> Handle(GetFinanceDashboardQuery request, CancellationToken ct)
    {
        var filter = request.Filter;

        return new FinanceDashboardDto(
            _timeProvider.UtcNow(),
            await _finance.BaseCurrencyAsync(ct),
            await _finance.ProfitAndLossAsync(filter, ct),
            await ByMonthAsync(filter, ct),
            await _finance.ReceivablesAsync(filter, _timeProvider.UtcToday(), ct),
            await _finance.PayablesAsync(filter, ct),
            await RevenueByCustomerAsync(filter, ct),
            await _db.ReportExpenses(filter)
                .GroupBy(e => e.Category)
                .Select(g => new ExpenseCategoryDto(g.Key, g.Sum(e => e.Amount)))
                .ToListAsync(ct));
    }

    /// <summary>Actual (confirmed) figures per month: invoiced revenue against vendor invoices and recorded expenses.</summary>
    private async Task<IReadOnlyList<MonthlyFinanceDto>> ByMonthAsync(DashboardFilter filter, CancellationToken ct)
    {
        var revenue = await _db.ReportCustomerInvoices(filter)
            .GroupBy(i => new { i.InvoiceDate.Year, i.InvoiceDate.Month })
            .Select(g => new MonthAmount(g.Key.Year, g.Key.Month, g.Sum(i => i.Subtotal)))
            .ToListAsync(ct);
        var carrierCosts = await _db.ReportVendorCosts(filter)
            .GroupBy(i => new { i.InvoiceDate.Year, i.InvoiceDate.Month })
            .Select(g => new MonthAmount(g.Key.Year, g.Key.Month, g.Sum(i => i.Total)))
            .ToListAsync(ct);
        var expenses = await _db.ReportExpenses(filter)
            .GroupBy(e => new { e.IncurredOn.Year, e.IncurredOn.Month })
            .Select(g => new MonthAmount(g.Key.Year, g.Key.Month, g.Sum(e => e.Amount)))
            .ToListAsync(ct);

        var costs = carrierCosts.Concat(expenses).ToList();
        return revenue.Concat(costs)
            .Select(m => (m.Year, m.Month))
            .Distinct()
            .OrderBy(m => m.Year).ThenBy(m => m.Month)
            .Select(m =>
            {
                var monthRevenue = revenue.Where(r => r.Year == m.Year && r.Month == m.Month).Sum(r => r.Amount);
                var monthCosts = costs.Where(c => c.Year == m.Year && c.Month == m.Month).Sum(c => c.Amount);
                return new MonthlyFinanceDto(m.Year, m.Month, monthRevenue, monthCosts, monthRevenue - monthCosts);
            })
            .ToList();
    }

    private async Task<IReadOnlyList<CustomerRevenueDto>> RevenueByCustomerAsync(DashboardFilter filter, CancellationToken ct)
    {
        var top = await _db.ReportCustomerInvoices(filter)
            .GroupBy(i => i.CustomerId)
            .OrderByDescending(g => g.Sum(i => i.Subtotal))
            .Take(ReportingDefaults.TopCount)
            .Select(g => new { CustomerId = g.Key, Invoices = g.Count(), Revenue = g.Sum(i => i.Subtotal) })
            .ToListAsync(ct);

        var ids = top.Select(t => t.CustomerId).ToArray();
        var names = await _db.Customers.AsNoTracking().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        return top
            .Select(t => new CustomerRevenueDto(t.CustomerId, names.GetValueOrDefault(t.CustomerId, DisplayText.Unknown), t.Invoices, t.Revenue))
            .ToList();
    }
}
