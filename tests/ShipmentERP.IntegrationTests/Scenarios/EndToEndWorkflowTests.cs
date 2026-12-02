using ShipmentERP.Application.Shipments;
using ShipmentERP.Domain.Enums;
using ShipmentERP.IntegrationTests.Infrastructure;

namespace ShipmentERP.IntegrationTests.Scenarios;

/// <summary>
/// The required 16-step business scenario through the public API, with a different user per department.
/// Covers ERP-01 … ERP-10 end to end.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class EndToEndWorkflowTests
{
    private const decimal DispatchedQuantity = 10m;

    private readonly WorkflowDriver _workflow;

    public EndToEndWorkflowTests(ShipmentErpFactory factory) => _workflow = new WorkflowDriver(factory);

    [Fact]
    public async Task A_customer_request_flows_through_every_department_to_a_profitable_paid_shipment()
    {
        // Sales (steps 1–3, ERP-01, ERP-02)
        var customer = await _workflow.DemoCustomerAsync();
        var order = await _workflow.SellAsync(customer.Id);
        order.CustomerId.Should().Be(customer.Id);
        order.Status.Should().Be(SalesOrderStatus.Confirmed);

        // Operations + Procurement (steps 4–9, ERP-03, ERP-04)
        var shipmentId = await _workflow.CreateShipmentAsync(order);
        var purchaseOrder = await _workflow.BuyCarrierAsync(shipmentId);
        await _workflow.AssignCarrierAsync(shipmentId, purchaseOrder.VendorId);

        // Warehouse (steps 5 and 10, ERP-05)
        await _workflow.ReceiveAndDispatchAsync(shipmentId, customer.Id, DispatchedQuantity);

        // Transport and delivery (steps 11–13, ERP-06, ERP-07)
        await _workflow.DeliverAsync(shipmentId);
        var operations = await _workflow.As(DemoUsers.OperationsAgent);
        var shipment = await operations.GetAsync<ShipmentDetailsDto>(ApiPaths.Of(ApiPaths.Shipments, shipmentId));
        shipment.Status.Should().Be(ShipmentStatus.Delivered);
        shipment.DeliveredAtUtc.Should().NotBeNull();
        shipment.OriginWarehouseId.Should().NotBeNull();

        // Finance (steps 14–15, ERP-08, ERP-09)
        var invoice = await _workflow.WaitForInvoiceAsync(shipmentId);
        invoice.CustomerId.Should().Be(customer.Id);
        invoice.Total.Should().Be(order.Total);
        await _workflow.PayInvoiceAsync(invoice);
        var vendorInvoice = await _workflow.SettleCarrierAsync(purchaseOrder);
        vendorInvoice.ShipmentId.Should().Be(shipmentId);

        // Management (step 16, ERP-10): invoiced revenue minus confirmed carrier cost, no longer an estimate
        var profitability = await _workflow.ProfitabilityAsync(shipmentId);
        profitability.Revenue.Should().Be(invoice.Subtotal);
        profitability.CarrierCost.Should().Be(purchaseOrder.Amount);
        profitability.IsEstimate.Should().BeFalse();
        profitability.Profit.Should().Be(profitability.Revenue - profitability.TotalCost);
    }
}
