using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Application.Common.Security;

namespace ShipmentERP.UnitTests.Domain;

public class ApprovalRequestTests
{
    private static readonly Guid Requester = Guid.NewGuid();
    private static readonly Guid Manager = Guid.NewGuid();

    private static ApprovalRequest NewRequest(decimal amount = 50_000m)
    {
        var policy = ApprovalPolicy.Create("Quotations up to 100K", ApprovableDocumentType.Quotation, 0, 100_000m, Roles.SalesManager);
        return ApprovalRequest.Create(ApprovableDocumentType.Quotation, Guid.NewGuid(), "QT-2026-000001", amount, "EGP", policy, Requester, TestData.Now);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(99_999.99, true)]
    [InlineData(100_000, false)]
    public void Policy_matches_amount_range(decimal amount, bool expected)
    {
        var policy = ApprovalPolicy.Create("Up to 100K", ApprovableDocumentType.Quotation, 0, 100_000m, Roles.SalesManager);

        policy.Matches(ApprovableDocumentType.Quotation, amount).Should().Be(expected);
        policy.Matches(ApprovableDocumentType.PurchaseOrder, amount).Should().BeFalse();
    }

    [Fact]
    public void Approval_records_history_and_raises_event()
    {
        var request = NewRequest();

        request.Approve(Manager, "OK", TestData.Now.AddHours(1));

        request.Status.Should().Be(ApprovalStatus.Approved);
        request.History.Select(h => h.Action).Should().Equal(ApprovalAction.Submitted, ApprovalAction.Approved);
        request.DomainEvents.OfType<ApprovalRequestApproved>().Single().DocumentId.Should().Be(request.DocumentId);
    }

    [Fact]
    public void Rejection_requires_a_reason()
    {
        var request = NewRequest();

        var act = () => request.Reject(Manager, " ", TestData.Now);

        act.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Requester_cannot_approve_own_request()
    {
        var request = NewRequest();

        var act = () => request.Approve(Requester, null, TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(ApprovalRequestErrors.SelfApproval);
    }

    [Fact]
    public void A_decided_request_cannot_be_decided_again()
    {
        var request = NewRequest();
        request.Reject(Manager, "Margin too low", TestData.Now);

        var act = () => request.Approve(Manager, null, TestData.Now);

        act.Should().Throw<BusinessRuleException>().Which.Error.Should().Be(ApprovalRequestErrors.AlreadyDecided(ApprovalStatus.Rejected));
    }
}
