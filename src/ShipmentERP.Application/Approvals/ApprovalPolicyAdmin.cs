using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Approvals;

public sealed record ApprovalPolicyDto(
    Guid Id, string Name, ApprovableDocumentType DocumentType, decimal MinAmount, decimal? MaxAmount, string RequiredRole,
    Guid? ApproverDepartmentId, string? ApproverDepartmentName, bool IsActive);

/// <summary>Checks shared by creating and changing policies: the role must exist, the department must exist, ranges must not overlap.</summary>
internal static class ApprovalPolicyRules
{
    private const string Area = nameof(ApprovalPolicy);

    public static Error UnknownRole(string role) => Error.For(Area, nameof(UnknownRole), $"Role {role} does not exist.");

    public static async Task EnsureValidAsync(this IApplicationDbContext db, ApprovalPolicy policy, CancellationToken ct)
    {
        if (!Roles.All.Contains(policy.RequiredRole))
            throw new BusinessRuleException(UnknownRole(policy.RequiredRole));

        if (policy.ApproverDepartmentId is { } departmentId && !await db.Departments.AnyAsync(d => d.Id == departmentId, ct))
            throw NotFoundException.For<Department>(departmentId);

        // Two active policies for the same amount would make the approver ambiguous.
        var others = await db.ApprovalPolicies
            .Where(p => p.Id != policy.Id && p.IsActive && p.DocumentType == policy.DocumentType)
            .ToListAsync(ct);
        var clash = others.FirstOrDefault(policy.Overlaps);
        if (clash is not null)
            throw new BusinessRuleException(ApprovalPolicyErrors.Overlapping(clash.Name));
    }
}
