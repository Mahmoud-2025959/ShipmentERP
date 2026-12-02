using ShipmentERP.Application.Reporting;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.UnitTests.Application;

public class ReportTablesTests
{
    [Theory]
    [InlineData("OnTimeRate", "On time rate")]
    [InlineData("Overdue1To30", "Overdue 1 to 30")]
    [InlineData("OverdueOver60", "Overdue over 60")]
    [InlineData("Shipments", "Shipments")]
    public void Headers_are_derived_from_property_names(string propertyName, string expected) =>
        ReportTables.Humanize(propertyName).Should().Be(expected);

    [Fact]
    public void A_kpi_record_becomes_a_metric_value_table_without_identifiers()
    {
        var kpis = new ShipmentKpisDto(Total: 10, InProgress: 3, Delivered: 6, Delayed: 1, Cancelled: 0);

        var table = ReportTables.Kpis(nameof(ExecutiveDashboardDto.Shipments), kpis);

        table.Title.Should().Be("Shipments");
        table.Rows.Should().HaveCount(5);
        table.Rows[1].Should().Equal("In progress", 3);
    }

    [Fact]
    public void A_list_becomes_one_row_per_item_and_skips_guid_columns()
    {
        var vendors = new[]
        {
            new CarrierDelayDto(Guid.NewGuid(), "FastLane Trucking", DelayedNow: 2, LateDeliveries: 1),
            new CarrierDelayDto(null, ReportingTexts.OwnFleet, DelayedNow: 0, LateDeliveries: 3)
        };

        var table = ReportTables.Rows(nameof(OperationsDashboardDto.DelayedByCarrier), vendors);

        table.Columns.Should().Equal("Carrier name", "Delayed now", "Late deliveries");
        table.Rows.Should().HaveCount(2);
        table.Rows[1][0].Should().Be(ReportingTexts.OwnFleet);
    }

    [Fact]
    public void Report_values_are_formatted_with_the_invariant_culture()
    {
        ReportValueFormatter.Format(1234.5m).Should().Be("1,234.5");
        ReportValueFormatter.Format(new DateOnly(2026, 12, 1)).Should().Be("2026-12-01");
        ReportValueFormatter.Format(ShipmentStatus.InTransit).Should().Be(nameof(ShipmentStatus.InTransit));
    }
}
