using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Approvals;

public sealed record ApproveRequestCommand(Guid ApprovalRequestId, string? Comment) : IRequest<ApprovalStatus>;

public sealed record RejectRequestCommand(Guid ApprovalRequestId, string Comment) : IRequest<ApprovalStatus>;

internal sealed class RejectRequestValidator : AbstractValidator<RejectRequestCommand>
{
    public RejectRequestValidator()
    {
        RuleFor(x => x.Comment).NotEmpty().MaximumLength(1000).WithMessage("A rejection reason is required.");
    }
}

/// <summary>
/// Records the decision only. The owning module (Sales, Procurement, Finance) reacts to the
/// ApprovalRequestApproved / ApprovalRequestRejected events — approvals know nothing about quotations.
/// </summary>
internal sealed class DecideApprovalHandler :
    IRequestHandler<ApproveRequestCommand, ApprovalStatus>,
    IRequestHandler<RejectRequestCommand, ApprovalStatus>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;
    private readonly TimeProvider _timeProvider;

    public DecideApprovalHandler(IApplicationDbContext db, ICurrentUser user, TimeProvider timeProvider)
    {
        _db = db;
        _user = user;
        _timeProvider = timeProvider;
    }

    public async Task<ApprovalStatus> Handle(ApproveRequestCommand request, CancellationToken ct)
    {
        var (approval, approverId) = await LoadAndAuthorizeAsync(request.ApprovalRequestId, ct);
        approval.Approve(approverId, request.Comment, _timeProvider.GetUtcNow().UtcDateTime);
        await _db.SaveChangesAsync(ct);
        return approval.Status;
    }

    public async Task<ApprovalStatus> Handle(RejectRequestCommand request, CancellationToken ct)
    {
        var (approval, approverId) = await LoadAndAuthorizeAsync(request.ApprovalRequestId, ct);
        approval.Reject(approverId, request.Comment, _timeProvider.GetUtcNow().UtcDateTime);
        await _db.SaveChangesAsync(ct);
        return approval.Status;
    }

    private async Task<(ApprovalRequest Approval, Guid ApproverId)> LoadAndAuthorizeAsync(Guid id, CancellationToken ct)
    {
        var approval = await _db.ApprovalRequests.Include(a => a.History).FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("ApprovalRequest", id);

        var approverId = _user.UserId ?? throw new ForbiddenAccessException("Authentication required.");

        if (!_user.IsInRole(Roles.Admin))
        {
            if (!_user.IsInRole(approval.RequiredRole))
                throw new ForbiddenAccessException($"This approval requires the role '{approval.RequiredRole}'.");

            if (approval.ApproverDepartmentId.HasValue && approval.ApproverDepartmentId != _user.DepartmentId)
                throw new ForbiddenAccessException("This approval must be decided by the responsible department.");
        }

        return (approval, approverId);
    }
}
