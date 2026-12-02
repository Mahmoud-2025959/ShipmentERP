using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.UnitTests.Domain;

public class ReportingTests
{
    [Fact]
    public void A_shipment_still_open_after_its_planned_delivery_date_counts_as_delayed()
    {
        var (_, _, order) = TestData.ConfirmedOrder();
        var shipment = Shipment.CreateFromSalesOrder(order, "SH-2026-000001", TestData.Today.AddDays(-5), TestData.Today.AddDays(-1), TestData.Now);

        var delayed = ShipmentMetrics.DelayedOn(TestData.Today).Compile();

        delayed(shipment).Should().BeTrue();
        ShipmentMetrics.OpenStatuses.Should().Contain(shipment.Status);
        ShipmentMetrics.InProgressStatuses.Should().NotContain(shipment.Status);
    }

    [Fact]
    public void A_delivery_after_the_planned_date_is_late()
    {
        ShipmentMetrics.IsLateDelivery(TestData.Now, TestData.Today.AddDays(-1)).Should().BeTrue();
        ShipmentMetrics.IsLateDelivery(TestData.Now, TestData.Today).Should().BeFalse();
    }

    [Fact]
    public void A_vendor_evaluation_scores_three_criteria_and_averages_them()
    {
        var evaluation = VendorEvaluation.Record(Guid.NewGuid(), null, TestData.Today, 5, 4, 4, "Reliable");

        evaluation.OverallScore.Should().Be(4.33m);
    }

    [Fact]
    public void A_score_outside_one_to_five_is_rejected()
    {
        var act = () => VendorEvaluation.Record(Guid.NewGuid(), null, TestData.Today, 6, 4, 4, null);

        act.Should().Throw<BusinessRuleException>()
            .Which.Error.Should().Be(ValidationErrors.OutOfRange(VendorEvaluationFields.OnTimeScore.Name, VendorEvaluation.MinScore, VendorEvaluation.MaxScore));
    }

    [Fact]
    public void Only_an_approved_order_of_the_same_vendor_can_be_evaluated()
    {
        var purchaseRequest = PurchaseRequest.Open("PR-2026-000001", Guid.NewGuid(), "No own truck available");
        var vendorId = Guid.NewGuid();
        var quotation = purchaseRequest.AddQuotation(vendorId, 8_000m, "EGP", 2, TestData.Today.AddDays(7), null, TestData.Today);
        purchaseRequest.SelectQuotation(quotation.Id, TestData.Today);
        var order = PurchaseOrder.CreateFrom(purchaseRequest, quotation, "PO-2026-000001");

        var notApproved = () => VendorEvaluation.Record(vendorId, order, TestData.Today, 4, 4, 4, null);
        notApproved.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(VendorEvaluationErrors.OrderNotApproved);

        order.SubmitForApproval();
        order.Approve();
        var otherVendor = () => VendorEvaluation.Record(Guid.NewGuid(), order, TestData.Today, 4, 4, 4, null);
        otherVendor.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(VendorEvaluationErrors.OrderOfAnotherVendor);

        VendorEvaluation.Record(vendorId, order, TestData.Today, 4, 4, 4, null).PurchaseOrderId.Should().Be(order.Id);
    }

    [Fact]
    public void Company_profit_uses_the_same_rule_as_shipment_profitability()
    {
        var result = new ShipmentERP.Domain.Finance.ShipmentProfitability(
            Revenue: 100_000m, RevenueIsInvoiced: true, CarrierCost: 60_000m, CarrierCostIsEstimated: true, Expenses: 10_000m);

        result.Profit.Should().Be(30_000m);
        result.Margin.Should().Be(0.3m);
        result.IsEstimate.Should().BeTrue();
    }
}
