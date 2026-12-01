using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Approvals;

public sealed class ApprovalHistory : Entity
{
    public Guid ApprovalRequestId { get; private set; }
    public ApprovalAction Action { get; private set; }
    public Guid ActorUserId { get; private set; }
    public string? Comment { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }

    private ApprovalHistory() { }

    internal ApprovalHistory
        (Guid approvalRequestId, ApprovalAction action, Guid actorUserId, string? comment, DateTime occurredAtUtc)
    {
        ApprovalRequestId = approvalRequestId;
        Action = action;
        ActorUserId = actorUserId;
        Comment = comment;
        OccurredAtUtc = occurredAtUtc;
    }
}
