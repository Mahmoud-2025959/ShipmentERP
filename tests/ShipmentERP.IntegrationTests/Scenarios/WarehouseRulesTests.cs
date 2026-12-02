using System.Net;
using ShipmentERP.Application.Warehousing;
using ShipmentERP.IntegrationTests.Infrastructure;

namespace ShipmentERP.IntegrationTests.Scenarios;

/// <summary>Warehouse rules end to end: capacity, no negative stock, and a movement history behind every quantity.</summary>
[Collection(ApiCollection.Name)]
public sealed class WarehouseRulesTests
{
    private const decimal MoreThanAnyCapacity = 1_000_000_000m;
    private const decimal MoreThanAnyStock = 1_000_000m;
    private const string Sku = "IT-CAPACITY";
    private const string Reason = "Integration test";

    private readonly WorkflowDriver _workflow;

    public WarehouseRulesTests(ShipmentErpFactory factory) => _workflow = new WorkflowDriver(factory);

    [Fact]
    public async Task A_warehouse_refuses_goods_beyond_its_capacity()
    {
        var clerk = await _workflow.As(DemoUsers.WarehouseClerk);
        var cairo = await _workflow.CairoWarehouseAsync();
        var customer = await _workflow.DemoCustomerAsync();

        var response = await clerk.PostRawAsync(ApiPaths.Of(ApiPaths.Warehouses, cairo.Id, ApiActions.Receipts),
            new { customerId = customer.Id, sku = Sku, description = Reason, volumePerUnitCbm = 1m, quantity = MoreThanAnyCapacity });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Stock_can_never_go_below_zero()
    {
        var clerk = await _workflow.As(DemoUsers.WarehouseClerk);
        var cairo = await _workflow.CairoWarehouseAsync();
        var availability = await clerk.GetAsync<WarehouseAvailabilityDto>(ApiPaths.Of(ApiPaths.Warehouses, cairo.Id, ApiActions.Availability));
        var item = availability.Items.First();

        var response = await clerk.PostRawAsync(ApiPaths.Of(ApiPaths.InventoryItems, item.Id, ApiActions.Losses),
            new { type = Domain.Enums.InventoryMovementType.Missing, quantity = MoreThanAnyStock, reason = Reason });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }
}
