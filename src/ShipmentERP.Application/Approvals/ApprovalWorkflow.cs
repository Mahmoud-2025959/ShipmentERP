using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Approvals;

/// <summary>
/// Entry point for any module that needs an approval. It picks the matching policy (data, not code)
/// and opens an ApprovalRequest. Returns null when no policy applies, meaning the document is auto-approved.
/// </summary>
public interface IApprovalWorkflow
{
    Task<ApprovalRequest?> StartAsync(
        ApprovableDocumentType documentType, Guid documentId, string documentNumber, decimal amount, string currency,
        CancellationToken cancellationToken);
}

internal sealed class ApprovalWorkflow : IApprovalWorkflow
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public ApprovalWorkflow(IApplicationDbContext db, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _db = db;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<ApprovalRequest?> StartAsync(
        ApprovableDocumentType documentType, Guid documentId, string documentNumber, decimal amount, string currency,
        CancellationToken cancellationToken)
    {
        var requesterId = _currentUser.UserId
            ?? throw new ForbiddenAccessException("Only an authenticated user can submit documents for approval.");

        var policy = await _db.ApprovalPolicies
            .Where(p => p.IsActive && p.DocumentType == documentType && p.MinAmount <= amount && (p.MaxAmount == null || amount < p.MaxAmount))
            .OrderByDescending(p => p.MinAmount)
            .FirstOrDefaultAsync(cancellationToken);

        if (policy is null)
            return null;

        var request = ApprovalRequest.Create(
            documentType, documentId, documentNumber, amount, currency, policy, requesterId, _timeProvider.GetUtcNow().UtcDateTime);

        _db.ApprovalRequests.Add(request);
        return request;
    }
}
