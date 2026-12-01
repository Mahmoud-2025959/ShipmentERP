using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Approvals;

public sealed record ApprovalRequestDto(
    Guid Id, ApprovableDocumentType DocumentType, Guid DocumentId, string DocumentNumber, decimal Amount, string Currency,
    string RequiredRole, ApprovalStatus Status, Guid RequestedByUserId, DateTime RequestedAtUtc,
    Guid? DecidedByUserId, DateTime? DecidedAtUtc, string? DecisionComment);

public sealed record ApprovalHistoryDto(ApprovalAction Action, Guid ActorUserId, string? Comment, DateTime OccurredAtUtc);

public sealed record ApprovalRequestDetailsDto(ApprovalRequestDto Request, IReadOnlyList<ApprovalHistoryDto> History);

/// <summary>Pending approvals the current user is allowed to decide (by role and department).</summary>
public sealed record GetMyPendingApprovalsQuery : IRequest<IReadOnlyList<ApprovalRequestDto>>;

/// <summary>Approval overview for management: everything, optionally filtered.</summary>
public sealed record GetApprovalRequestsQuery(ApprovalStatus? Status, ApprovableDocumentType? DocumentType) : IRequest<IReadOnlyList<ApprovalRequestDto>>;

public sealed record GetApprovalRequestQuery(Guid Id) : IRequest<ApprovalRequestDetailsDto>;

internal sealed class ApprovalQueryHandlers :
    IRequestHandler<GetMyPendingApprovalsQuery, IReadOnlyList<ApprovalRequestDto>>,
    IRequestHandler<GetApprovalRequestsQuery, IReadOnlyList<ApprovalRequestDto>>,
    IRequestHandler<GetApprovalRequestQuery, ApprovalRequestDetailsDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _user;

    public ApprovalQueryHandlers(IApplicationDbContext db, ICurrentUser user)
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

        return await query.OrderBy(a => a.RequestedAtUtc).Select(Projection).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ApprovalRequestDto>> Handle(GetApprovalRequestsQuery request, CancellationToken ct)
    {
        var query = _db.ApprovalRequests.AsNoTracking();
        if (request.Status.HasValue) query = query.Where(a => a.Status == request.Status);
        if (request.DocumentType.HasValue) query = query.Where(a => a.DocumentType == request.DocumentType);

        return await query.OrderByDescending(a => a.RequestedAtUtc).Take(200).Select(Projection).ToListAsync(ct);
    }

    public async Task<ApprovalRequestDetailsDto> Handle(GetApprovalRequestQuery request, CancellationToken ct)
    {
        var entity = await _db.ApprovalRequests.AsNoTracking()
            .Include(a => a.History)
            .FirstOrDefaultAsync(a => a.Id == request.Id, ct)
            ?? throw new NotFoundException("ApprovalRequest", request.Id);

        var dto = Projection.Compile()(entity);
        var history = entity.History
            .OrderBy(h => h.OccurredAtUtc)
            .Select(h => new ApprovalHistoryDto(h.Action, h.ActorUserId, h.Comment, h.OccurredAtUtc))
            .ToList();

        return new ApprovalRequestDetailsDto(dto, history);
    }

    private static readonly System.Linq.Expressions.Expression<Func<Domain.Approvals.ApprovalRequest, ApprovalRequestDto>> Projection =
        a => new ApprovalRequestDto(
            a.Id, a.DocumentType, a.DocumentId, a.DocumentNumber, a.Amount, a.Currency, a.RequiredRole, a.Status,
            a.RequestedByUserId, a.RequestedAtUtc, a.DecidedByUserId, a.DecidedAtUtc, a.DecisionComment);
}
