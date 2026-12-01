using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Domain.Approvals;

/// <summary>
/// Generic approval for any approvable document. The requesting module only learns the outcome
/// through <see cref="ApprovalRequestApproved"/> / <see cref="ApprovalRequestRejected"/> events.
/// </summary>
public sealed class ApprovalRequest : AuditableEntity
{
    private readonly List<ApprovalHistory> _history = new();

    public ApprovableDocumentType DocumentType { get; private set; }
    public Guid DocumentId { get; private set; }
    public string DocumentNumber { get; private set; } = default!;
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = default!;
    public Guid? PolicyId { get; private set; }
    public string RequiredRole { get; private set; } = default!;
    public Guid? ApproverDepartmentId { get; private set; }
    public ApprovalStatus Status { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public DateTime RequestedAtUtc { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTime? DecidedAtUtc { get; private set; }
    public string? DecisionComment { get; private set; }

    public IReadOnlyCollection<ApprovalHistory> History => _history.AsReadOnly();

    private ApprovalRequest() { }

    public static ApprovalRequest Create(
        ApprovableDocumentType documentType, Guid documentId, string documentNumber, decimal amount, string currency,
        ApprovalPolicy policy, Guid requestedByUserId, DateTime nowUtc)
    {
        var request = new ApprovalRequest
        {
            DocumentType = documentType,
            DocumentId = Guard.NotEmpty(documentId, "ApprovalRequest.DocumentId"),
            DocumentNumber = Guard.NotEmpty(documentNumber, "ApprovalRequest.DocumentNumber", 30),
            Amount = amount,
            Currency = Guard.NotEmpty(currency, "ApprovalRequest.Currency", 3),
            PolicyId = policy.Id,
            RequiredRole = policy.RequiredRole,
            ApproverDepartmentId = policy.ApproverDepartmentId,
            Status = ApprovalStatus.Pending,
            RequestedByUserId = requestedByUserId,
            RequestedAtUtc = nowUtc
        };

        request._history.Add(new ApprovalHistory(request.Id, ApprovalAction.Submitted, requestedByUserId, null, nowUtc));
        request.Raise(new ApprovalRequested
            (request.Id, documentType, request.DocumentId, request.DocumentNumber, request.RequiredRole));
        return request;
    }

    public void Approve(Guid approverUserId, string? comment, DateTime nowUtc)
    {
        Decide(approverUserId, comment, nowUtc);
        Status = ApprovalStatus.Approved;
        _history.Add(new ApprovalHistory(Id, ApprovalAction.Approved, approverUserId, DecisionComment, nowUtc));
        Raise(new ApprovalRequestApproved(Id, DocumentType, DocumentId, DocumentNumber, approverUserId));
    }

    public void Reject(Guid approverUserId, string comment, DateTime nowUtc)
    {
        var reason = Guard.NotEmpty(comment, "ApprovalRequest.Comment", 1000);
        Decide(approverUserId, reason, nowUtc);
        Status = ApprovalStatus.Rejected;
        _history.Add(new ApprovalHistory(Id, ApprovalAction.Rejected, approverUserId, reason, nowUtc));
        Raise(new ApprovalRequestRejected(Id, DocumentType, DocumentId, DocumentNumber, approverUserId, reason));
    }

    private void Decide(Guid approverUserId, string? comment, DateTime nowUtc)
    {
        if (Status != ApprovalStatus.Pending)
            throw new BusinessRuleException("Approval.AlreadyDecided", $"Approval request is already {Status}.");
        if (approverUserId == RequestedByUserId)
            throw new BusinessRuleException("Approval.SelfApproval", "The requester cannot decide on their own request.");

        DecidedByUserId = approverUserId;
        DecidedAtUtc = nowUtc;
        DecisionComment = Guard.Optional(comment, "ApprovalRequest.Comment", 1000);
    }
}
