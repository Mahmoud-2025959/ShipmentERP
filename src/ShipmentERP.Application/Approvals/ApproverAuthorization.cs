using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Approvals;

namespace ShipmentERP.Application.Approvals;

/// <summary>An approval request the current user is allowed to decide.</summary>
public sealed record AuthorizedApproval(ApprovalRequest Request, Guid ApproverId);

/// <summary>Loads an approval request and checks that the current user may decide it (role and department).</summary>
public interface IApproverAuthorization
{
    Task<AuthorizedApproval> AuthorizeAsync(Guid approvalRequestId, CancellationToken cancellationToken);
}

internal sealed class ApproverAuthorization : IApproverAuthorization
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public ApproverAuthorization(IApplicationDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<AuthorizedApproval> AuthorizeAsync(Guid approvalRequestId, CancellationToken cancellationToken)
    {
        var approval = await _db.ApprovalRequests
            .Include(a => a.History)
            .FirstOrDefaultAsync(a => a.Id == approvalRequestId, cancellationToken)
            ?? throw NotFoundException.For<ApprovalRequest>(approvalRequestId);

        var approverId = _user.UserId ?? throw new ForbiddenAccessException(AccessErrors.AuthenticationRequired);

        if (!_user.IsInRole(Roles.Admin))
        {
            if (!_user.IsInRole(approval.RequiredRole))
                throw new ForbiddenAccessException(AccessErrors.WrongApproverRole(approval.RequiredRole));

            if (approval.ApproverDepartmentId.HasValue && approval.ApproverDepartmentId != _user.DepartmentId)
                throw new ForbiddenAccessException(AccessErrors.WrongApproverDepartment);
        }

        return new AuthorizedApproval(approval, approverId);
    }
}
