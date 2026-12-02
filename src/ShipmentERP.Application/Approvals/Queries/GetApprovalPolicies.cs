using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Approvals;

public sealed record GetApprovalPoliciesQuery(ApprovableDocumentType? DocumentType, bool? IsActive) : IRequest<IReadOnlyList<ApprovalPolicyDto>>;

internal sealed class GetApprovalPoliciesHandler : IRequestHandler<GetApprovalPoliciesQuery, IReadOnlyList<ApprovalPolicyDto>>
{
    private readonly IApplicationDbContext _db;

    public GetApprovalPoliciesHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ApprovalPolicyDto>> Handle(GetApprovalPoliciesQuery request, CancellationToken ct)
    {
        var policies = _db.ApprovalPolicies.AsNoTracking();
        if (request.DocumentType.HasValue) policies = policies.Where(p => p.DocumentType == request.DocumentType);
        if (request.IsActive.HasValue) policies = policies.Where(p => p.IsActive == request.IsActive);

        return await (
            from p in policies
            join d in _db.Departments on p.ApproverDepartmentId equals (Guid?)d.Id into departments
            from d in departments.DefaultIfEmpty()
            orderby p.DocumentType, p.MinAmount
            select new ApprovalPolicyDto(
                p.Id, p.Name, p.DocumentType, p.MinAmount, p.MaxAmount, p.RequiredRole, p.ApproverDepartmentId, d == null ? null : d.Name, p.IsActive))
            .ToListAsync(ct);
    }
}
