using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Approvals;
using System.Linq.Expressions;

namespace ShipmentERP.Application.Approvals;

/// <summary>Pending approvals the current user is allowed to decide (by role and department).</summary>
public sealed record GetMyPendingApprovalsQuery : IRequest<IReadOnlyList<ApprovalRequestDto>>;

internal sealed class GetMyPendingApprovalsHandler : IRequestHandler<GetMyPendingApprovalsQuery, IReadOnlyList<ApprovalRequestDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public GetMyPendingApprovalsHandler(IApplicationDbContext db, ICurrentUser user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<ApprovalRequestDto>> Handle(GetMyPendingApprovalsQuery request, CancellationToken ct)
    {
        var query = _db.ApprovalRequests.AsNoTracking().Where(a => a.Status == ApprovalStatus.Pending);

        if (!_user.IsInRole(Roles.Admin))
        {
            var roles = _user.Roles.ToList();
            var departmentId = _user.DepartmentId;
            query = query.Where(a => roles.Contains(a.RequiredRole) &&
                                     (a.ApproverDepartmentId == null || a.ApproverDepartmentId == departmentId));
        }

        return await query.OrderBy(a => a.RequestedAtUtc).Select(ApprovalRequestProjections.ToDto).ToListAsync(ct);
    }
}
