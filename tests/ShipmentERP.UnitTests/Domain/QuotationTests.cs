using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.UnitTests.Domain;

public class QuotationTests
{
    [Fact]
    public void Totals_are_calculated_from_lines_and_tax()
    {
        var quotation = TestData.DraftQuotation();

        quotation.Subtotal.Should().Be(11_500m);
        quotation.TaxAmount.Should().Be(1_610m);
        quotation.Total.Should().Be(13_110m);
    }

    [Fact]
    public void Creating_a_quotation_marks_the_request_as_quoted()
    {
        var request = TestData.Request();

        TestData.DraftQuotation(request);

        request.Status.Should().Be(ShipmentRequestStatus.Quoted);
    }

    [Fact]
    public void Cannot_submit_without_lines()
    {
        var quotation = Quotation.CreateFor(TestData.Request(), "QT-1", "EGP", TestData.Today.AddDays(5), 0.14m);

        var act = () => quotation.SubmitForApproval(TestData.Today);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(QuotationErrors.NoLines);
    }

    [Fact]
    public void Submitted_quotation_cannot_be_edited()
    {
        var quotation = TestData.DraftQuotation();
        quotation.SubmitForApproval(TestData.Today);

        var act = () => quotation.AddLine(ChargeType.Other, "Extra", 1, 100m);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(QuotationErrors.NotEditable(QuotationStatus.PendingApproval));
    }

    [Fact] // ERP-02
    public void Approved_quotation_converts_to_sales_order_with_same_values()
    {
        var (request, quotation, order) = TestData.ConfirmedOrder();

        quotation.Status.Should().Be(QuotationStatus.ConvertedToOrder);
        quotation.SalesOrderId.Should().Be(order.Id);
        order.CustomerId.Should().Be(request.CustomerId);
        order.Total.Should().Be(quotation.Total);
        order.Subtotal.Should().Be(quotation.Subtotal);
        order.Origin.Should().Be(request.Origin);
        order.Status.Should().Be(SalesOrderStatus.Confirmed);
        order.DomainEvents.Should().ContainSingle(e => e is SalesOrderCreated);
    }

    [Fact] // ERP-12
    public void Rejected_quotation_cannot_become_a_sales_order()
    {
        var request = TestData.Request();
        var quotation = TestData.DraftQuotation(request);
        quotation.SubmitForApproval(TestData.Today);
        quotation.Reject("Price below minimum margin");

        var act = () => SalesOrder.CreateFromQuotation(quotation, request, "SO-1");

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(SalesOrderErrors.QuotationNotApproved);
        quotation.RejectionReason.Should().Be("Price below minimum margin");
    }

    [Fact]
    public void Rejected_quotation_can_be_revised_and_resubmitted()
    {
        var quotation = TestData.DraftQuotation();
        quotation.SubmitForApproval(TestData.Today);
        quotation.Reject("Too expensive");

        quotation.Revise();
        quotation.AddLine(ChargeType.Other, "Discount adjustment", 1, 0m);
        quotation.SubmitForApproval(TestData.Today);

        quotation.Status.Should().Be(QuotationStatus.PendingApproval);
        quotation.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void A_quotation_can_only_be_converted_once()
    {
        var (request, quotation, _) = TestData.ConfirmedOrder();

        var act = () => SalesOrder.CreateFromQuotation(quotation, request, "SO-2");

        act.Should().Throw<BusinessRuleException>();
    }
}
