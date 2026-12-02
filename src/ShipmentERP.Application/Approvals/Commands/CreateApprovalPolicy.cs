using FluentValidation;
using MediatR;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Approvals;

/// <summary>Administration adds an approval rule: which role (and department) approves which documents in which amount range.</summary>
public sealed record CreateApprovalPolicyCommand(
    string Name, ApprovableDocumentType DocumentType, decimal MinAmount, decimal? MaxAmount, string RequiredRole, Guid? ApproverDepartmentId)
    : IRequest<Guid>;

internal sealed class CreateApprovalPolicyValidator : AbstractValidator<CreateApprovalPolicyCommand>
{
    public CreateApprovalPolicyValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(ApprovalPolicyFields.Name.MaxLength);
        RuleFor(x => x.DocumentType).IsInEnum();
        RuleFor(x => x.MinAmount).GreaterThanOrEqualTo(decimal.Zero);
        RuleFor(x => x.MaxAmount).GreaterThan(x => x.MinAmount).When(x => x.MaxAmount.HasValue);
        RuleFor(x => x.RequiredRole).NotEmpty().MaximumLength(ApprovalPolicyFields.RequiredRole.MaxLength);
    }
}

internal sealed class CreateApprovalPolicyHandler : IRequestHandler<CreateApprovalPolicyCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public CreateApprovalPolicyHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(CreateApprovalPolicyCommand request, CancellationToken ct)
    {
        var policy = ApprovalPolicy.Create(
            request.Name, request.DocumentType, request.MinAmount, request.MaxAmount, request.RequiredRole, request.ApproverDepartmentId);
        await _db.EnsureValidAsync(policy, ct);

        _db.ApprovalPolicies.Add(policy);
        await _db.SaveChangesAsync(ct);
        return policy.Id;
    }
}
