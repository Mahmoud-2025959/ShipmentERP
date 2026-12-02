using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Reporting;
using ShipmentERP.Domain.Enums;
using ShipmentERP.IntegrationTests.Infrastructure;

namespace ShipmentERP.IntegrationTests.Scenarios;

/// <summary>
/// ERP-14: the dashboard's aggregated numbers equal direct counts and sums over the source tables (written here
/// independently of the reporting code), and a drill-down list adds up to the figure it opens.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class DashboardConsistencyTests
{
    private const int OnePage = 1;

    private readonly ShipmentErpFactory _factory;

    public DashboardConsistencyTests(ShipmentErpFactory factory) => _factory = factory;

    [Fact]
    public async Task Executive_kpis_equal_direct_counts_and_sums_over_the_source_tables()
    {
        var management = await ApiClient.LoginAsync(_factory, DemoUsers.GeneralManager);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var dashboard = await management.GetAsync<ExecutiveDashboardDto>(ApiPaths.ExecutiveDashboard);

        var shipments = await db.Shipments.CountAsync(s => s.Status != ShipmentStatus.Cancelled);
        var delivered = await db.Shipments.CountAsync(s => s.Status == ShipmentStatus.Delivered);
        var revenue = await db.CustomerInvoices
            .Where(i => i.Status == CustomerInvoiceStatus.Issued || i.Status == CustomerInvoiceStatus.PartiallyPaid || i.Status == CustomerInvoiceStatus.Paid)
            .SumAsync(i => i.Subtotal);
        var receivables = await db.CustomerInvoices
            .Where(i => i.Status == CustomerInvoiceStatus.Issued || i.Status == CustomerInvoiceStatus.PartiallyPaid)
            .SumAsync(i => i.Total - i.AmountPaid);

        dashboard.Shipments.Total.Should().Be(shipments);
        dashboard.Shipments.Delivered.Should().Be(delivered);
        dashboard.ProfitAndLoss.Revenue.Should().Be(revenue);
        dashboard.Receivables.Outstanding.Should().Be(receivables);
        dashboard.Shipments.Total.Should().BeGreaterThan(0, "the demo history seeds about 60 shipments");
    }

    [Theory]
    [InlineData(ShipmentMetric.Delivered)]
    [InlineData(ShipmentMetric.Delayed)]
    [InlineData(ShipmentMetric.InProgress)]
    public async Task A_drill_down_lists_exactly_the_shipments_behind_the_figure(ShipmentMetric metric)
    {
        var management = await ApiClient.LoginAsync(_factory, DemoUsers.GeneralManager);

        var dashboard = await management.GetAsync<ExecutiveDashboardDto>(ApiPaths.ExecutiveDashboard);
        var rows = await management.GetAsync<PagedResult<DashboardShipmentDto>>(
            ApiPaths.Query(ApiPaths.DashboardShipments, (QueryParameters.Metric, metric), (QueryParameters.PageSize, OnePage)));

        var expected = metric switch
        {
            ShipmentMetric.Delivered => dashboard.Shipments.Delivered,
            ShipmentMetric.Delayed => dashboard.Shipments.Delayed,
            _ => dashboard.Shipments.InProgress
        };
        rows.TotalCount.Should().Be(expected);
    }
}
