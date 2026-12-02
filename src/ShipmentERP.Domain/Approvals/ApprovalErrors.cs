using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Approvals;

public static class ApprovalPolicyErrors
{
    public static readonly Error InvalidAmountRange = Error.For<ApprovalPolicy>(
        nameof(InvalidAmountRange), "Max amount must be greater than min amount.");

    public static Error Overlapping(string otherPolicy) => Error.For<ApprovalPolicy>(
        nameof(Overlapping), $"The amount range overlaps the active policy \"{otherPolicy}\".");
}

public static class ApprovalRequestErrors
{
    public static readonly Error SelfApproval = Error.For<ApprovalRequest>(
        nameof(SelfApproval), "The requester cannot decide on their own request.");

    public static Error AlreadyDecided(ApprovalStatus status) => Error.For<ApprovalRequest>(
        nameof(AlreadyDecided), $"Approval request is already {status}.");
}
