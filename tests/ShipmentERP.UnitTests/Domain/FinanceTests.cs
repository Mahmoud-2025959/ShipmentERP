using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.UnitTests.Domain;

public class FinanceTests
{
    private const string Currency = "EGP";
    private const int PaymentTermsDays = 30;
    private static readonly Guid DriverId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private static (SalesOrder Order, Shipment Shipment) DeliveredShipment()
    {
        var (_, _, order) = TestData.ConfirmedOrder();
        var shipment = Shipment.CreateFromSalesOrder(order, "SH-2026-000001", TestData.Today.AddDays(3), TestData.Today.AddDays(5), TestData.Now);
        shipment.Assign(null, DriverId, null, TestData.Now);
        shipment.AllocateWarehouse(WarehouseId);
        shipment.Dispatch(null, TestData.Now);
        shipment.MarkInTransit(null, null, TestData.Now);
        shipment.MarkOutForDelivery(null, TestData.Now);
        shipment.ConfirmDelivery("Receiver", null, null, TestData.Now);
        return (order, shipment);
    }

    private static CustomerInvoice IssuedInvoice()
    {
        var (order, shipment) = DeliveredShipment();
        return CustomerInvoice.IssueForDeliveredShipment("INV-2026-000001", shipment, order, TestData.Today, PaymentTermsDays);
    }

    private static PurchaseOrder ApprovedPurchaseOrder(decimal amount = 15_000m)
    {
        var request = PurchaseRequest.Open("PR-2026-000001", Guid.NewGuid(), "Own fleet fully booked");
        var quotation = request.AddQuotation(Guid.NewGuid(), amount, Currency, 2, TestData.Today.AddDays(7), null, TestData.Today);
        request.SelectQuotation(quotation.Id, TestData.Today);
        var order = PurchaseOrder.CreateFrom(request, quotation, "PO-2026-000001");
        order.SubmitForApproval();
        order.Approve();
        return order;
    }

    [Fact] // ERP-08
    public void Invoice_for_a_delivered_shipment_copies_the_sales_order_amounts_and_customer()
    {
        var (order, shipment) = DeliveredShipment();

        var invoice = CustomerInvoice.IssueForDeliveredShipment("INV-2026-000001", shipment, order, TestData.Today, PaymentTermsDays);

        invoice.CustomerId.Should().Be(order.CustomerId);
        invoice.ShipmentId.Should().Be(shipment.Id);
        invoice.Total.Should().Be(order.Total);
        invoice.Subtotal.Should().Be(order.Subtotal);
        invoice.DueDate.Should().Be(TestData.Today.AddDays(PaymentTermsDays));
        invoice.DomainEvents.Should().ContainSingle(e => e is CustomerInvoiceIssued);
    }

    [Fact]
    public void A_shipment_that_is_not_delivered_cannot_be_invoiced()
    {
        var (_, _, order) = TestData.ConfirmedOrder();
        var shipment = Shipment.CreateFromSalesOrder(order, "SH-2026-000002", TestData.Today, TestData.Today.AddDays(2), TestData.Now);

        var act = () => CustomerInvoice.IssueForDeliveredShipment("INV-2026-000002", shipment, order, TestData.Today, PaymentTermsDays);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(CustomerInvoiceErrors.ShipmentNotDelivered);
    }

    [Fact]
    public void Partial_then_full_payment_moves_the_invoice_to_paid()
    {
        var invoice = IssuedInvoice();

        Payment.Receive("PAY-2026-000001", invoice, 1_000m, Currency, PaymentMethod.BankTransfer, TestData.Today, null);
        invoice.Status.Should().Be(CustomerInvoiceStatus.PartiallyPaid);

        Payment.Receive("PAY-2026-000002", invoice, invoice.Outstanding, Currency, PaymentMethod.BankTransfer, TestData.Today, null);
        invoice.Status.Should().Be(CustomerInvoiceStatus.Paid);
        invoice.Outstanding.Should().Be(decimal.Zero);
        invoice.DomainEvents.Should().Contain(e => e is CustomerInvoicePaid);
    }

    [Fact]
    public void A_payment_cannot_exceed_the_outstanding_amount()
    {
        var invoice = IssuedInvoice();

        var act = () => Payment.Receive("PAY-2026-000001", invoice, invoice.Total + 1, Currency, PaymentMethod.Cash, TestData.Today, null);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(InvoiceErrors.Overpayment(invoice.Total, Currency));
    }

    [Fact]
    public void An_unpaid_invoice_is_overdue_after_its_due_date()
    {
        var invoice = IssuedInvoice();

        invoice.IsOverdue(invoice.DueDate).Should().BeFalse();
        invoice.IsOverdue(invoice.DueDate.AddDays(1)).Should().BeTrue();
    }

    [Fact] // ERP-09
    public void Vendor_invoice_is_linked_to_the_purchase_order_shipment_and_vendor()
    {
        var order = ApprovedPurchaseOrder();

        var invoice = VendorInvoice.Receive("VINV-2026-000001", "FL-7781", order, 15_000m, TestData.Today, TestData.Today.AddDays(30));

        invoice.Status.Should().Be(VendorInvoiceStatus.PendingApproval);
        invoice.ShipmentId.Should().Be(order.ShipmentId);
        invoice.VendorId.Should().Be(order.VendorId);
        invoice.DomainEvents.Should().ContainSingle(e => e is VendorInvoiceReceived);
    }

    [Fact]
    public void Vendor_invoice_cannot_exceed_the_purchase_order()
    {
        var order = ApprovedPurchaseOrder(15_000m);

        var act = () => VendorInvoice.Receive("VINV-2026-000001", "FL-7781", order, 15_001m, TestData.Today, TestData.Today.AddDays(30));

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(VendorInvoiceErrors.ExceedsPurchaseOrder(15_000m, Currency));
    }

    [Fact]
    public void Vendor_invoice_must_be_approved_before_it_is_paid()
    {
        var invoice = VendorInvoice.Receive("VINV-2026-000001", "FL-7781", ApprovedPurchaseOrder(), 15_000m, TestData.Today, TestData.Today.AddDays(30));

        var act = () => Payment.Pay("PAY-2026-000001", invoice, 15_000m, Currency, PaymentMethod.BankTransfer, TestData.Today, null);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should()
            .Be(VendorInvoiceErrors.InvalidStatus(VendorInvoiceOperation.Pay, VendorInvoiceStatus.PendingApproval));
    }

    [Fact] // ERP-10
    public void Profitability_is_revenue_minus_carrier_cost_and_expenses()
    {
        var profitability = new ShipmentProfitability(
            Revenue: 20_000m, RevenueIsInvoiced: true, CarrierCost: 15_000m, CarrierCostIsEstimated: false, Expenses: 1_000m);

        profitability.TotalCost.Should().Be(16_000m);
        profitability.Profit.Should().Be(4_000m);
        profitability.Margin.Should().Be(0.2m);
        profitability.IsEstimate.Should().BeFalse();
    }

    [Fact]
    public void Profitability_without_invoices_is_flagged_as_an_estimate()
    {
        var profitability = new ShipmentProfitability(20_000m, false, 15_000m, true, decimal.Zero);

        profitability.IsEstimate.Should().BeTrue();
    }
}
