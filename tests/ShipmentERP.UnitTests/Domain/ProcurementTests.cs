using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.UnitTests.Domain;

public class ProcurementTests
{
    private const string Currency = "EGP";
    private static readonly Guid ShipmentId = Guid.NewGuid();
    private static readonly Guid CarrierA = Guid.NewGuid();
    private static readonly Guid CarrierB = Guid.NewGuid();

    private static PurchaseRequest NewRequest() => PurchaseRequest.Open("PR-2026-000001", ShipmentId, "Own fleet fully booked");

    private static (PurchaseRequest Request, PurchaseOrder Order) NewOrder(decimal amount = 15_000m)
    {
        var request = NewRequest();
        var quotation = request.AddQuotation(CarrierA, amount, Currency, 2, TestData.Today.AddDays(7), null, TestData.Today);
        request.SelectQuotation(quotation.Id, TestData.Today);
        return (request, PurchaseOrder.CreateFrom(request, quotation, "PO-2026-000001"));
    }

    [Fact]
    public void Opening_a_request_links_it_to_the_shipment_and_raises_an_event()
    {
        var request = NewRequest();

        request.Status.Should().Be(PurchaseRequestStatus.Open);
        request.ShipmentId.Should().Be(ShipmentId);
        request.DomainEvents.Should().ContainSingle(e => e is PurchaseRequestOpened);
    }

    [Fact]
    public void Adding_a_quotation_marks_the_request_as_quoted()
    {
        var request = NewRequest();

        request.AddQuotation(CarrierA, 15_000m, Currency, 2, TestData.Today.AddDays(7), null, TestData.Today);

        request.Status.Should().Be(PurchaseRequestStatus.Quoted);
        request.Quotations.Should().ContainSingle(q => q.VendorId == CarrierA);
    }

    [Fact]
    public void A_vendor_can_quote_only_once_per_request()
    {
        var request = NewRequest();
        request.AddQuotation(CarrierA, 15_000m, Currency, 2, TestData.Today.AddDays(7), null, TestData.Today);

        var act = () => request.AddQuotation(CarrierA, 14_000m, Currency, 2, TestData.Today.AddDays(7), null, TestData.Today);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(PurchaseRequestErrors.DuplicateVendorQuotation);
    }

    [Fact]
    public void An_expired_quotation_cannot_be_selected()
    {
        var request = NewRequest();
        var quotation = request.AddQuotation(CarrierA, 15_000m, Currency, 2, TestData.Today, null, TestData.Today);

        var act = () => request.SelectQuotation(quotation.Id, TestData.Today.AddDays(1));

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(PurchaseRequestErrors.QuotationExpired);
    }

    [Fact]
    public void Selecting_a_quotation_creates_a_draft_order_with_the_quoted_carrier_and_price()
    {
        var (request, order) = NewOrder(18_500m);

        request.Status.Should().Be(PurchaseRequestStatus.Ordered);
        order.Status.Should().Be(PurchaseOrderStatus.Draft);
        order.VendorId.Should().Be(CarrierA);
        order.ShipmentId.Should().Be(ShipmentId);
        order.Amount.Should().Be(18_500m);
        order.DomainEvents.Should().ContainSingle(e => e is PurchaseOrderCreated);
    }

    [Fact]
    public void Approving_an_order_raises_the_event_operations_waits_for()
    {
        var (_, order) = NewOrder();
        order.SubmitForApproval();

        order.Approve();

        order.Status.Should().Be(PurchaseOrderStatus.Approved);
        order.DomainEvents.Should().Contain(e => e is PurchaseOrderApproved);
    }

    [Fact]
    public void A_draft_order_cannot_be_approved_without_submission()
    {
        var (_, order) = NewOrder();

        var act = () => order.Approve();

        act.Should().Throw<BusinessRuleException>().Which.Error.Should()
            .Be(PurchaseOrderErrors.InvalidStatus(PurchaseOrderOperation.Approve, PurchaseOrderStatus.Draft));
    }

    [Fact] // ERP-12 for procurement
    public void A_rejected_order_lets_procurement_select_another_quotation()
    {
        var request = NewRequest();
        var first = request.AddQuotation(CarrierA, 15_000m, Currency, 2, TestData.Today.AddDays(7), null, TestData.Today);
        var second = request.AddQuotation(CarrierB, 16_000m, Currency, 1, TestData.Today.AddDays(7), null, TestData.Today);
        request.SelectQuotation(first.Id, TestData.Today);
        var order = PurchaseOrder.CreateFrom(request, first, "PO-2026-000001");
        order.SubmitForApproval();

        order.Reject("Carrier rating too low");
        request.ReopenForSelection();
        request.SelectQuotation(second.Id, TestData.Today);

        order.Status.Should().Be(PurchaseOrderStatus.Rejected);
        order.DomainEvents.Should().Contain(e => e is PurchaseOrderRejected);
        request.SelectedQuotation!.VendorId.Should().Be(CarrierB);
    }

    [Fact]
    public void An_ordered_request_cannot_be_cancelled()
    {
        var (request, _) = NewOrder();

        var act = () => request.Cancel("No longer needed");

        act.Should().Throw<BusinessRuleException>().Which.Error.Should()
            .Be(PurchaseRequestErrors.InvalidStatus(PurchaseRequestStatus.Ordered));
    }
}
