using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Approvals;

namespace ShipmentERP.Application.Approvals;

/// <summary>
/// Changes an approval rule or switches it on/off. Requests already waiting keep the approver they were routed to;
/// the change applies to documents submitted from now on.
/// </summary>
public sealed record UpdateApprovalPolicyCommand(
    Guid PolicyId, string Name, decimal MinAmount, decimal? MaxAmount, string RequiredRole, Guid? ApproverDepartmentId, bool IsActive)
    : IRequest;

internal sealed class UpdateApprovalPolicyValidator : AbstractValidator<UpdateApprovalPolicyCommand>
{
    public UpdateApprovalPolicyValidator()
    {
        RuleFor(x => x.PolicyId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(ApprovalPolicyFields.Name.MaxLength);
        RuleFor(x => x.MinAmount).GreaterThanOrEqualTo(decimal.Zero);
        RuleFor(x => x.MaxAmount).GreaterThan(x => x.MinAmount).When(x => x.MaxAmount.HasValue);
        RuleFor(x => x.RequiredRole).NotEmpty().MaximumLength(ApprovalPolicyFields.RequiredRole.MaxLength);
    }
}

internal sealed class UpdateApprovalPolicyHandler : IRequestHandler<UpdateApprovalPolicyCommand>
{
    private readonly IApplicationDbContext _db;

    public UpdateApprovalPolicyHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(UpdateApprovalPolicyCommand request, CancellationToken ct)
    {
        var policy = await _db.ApprovalPolicies.FirstOrDefaultAsync(p => p.Id == request.PolicyId, ct)
            ?? throw NotFoundException.For<ApprovalPolicy>(request.PolicyId);

        policy.Change(request.Name, request.MinAmount, request.MaxAmount, request.RequiredRole, request.ApproverDepartmentId);
        if (request.IsActive)
            policy.Activate();
        else
            policy.Deactivate();

        if (policy.IsActive)
            await _db.EnsureValidAsync(policy, ct);

        await _db.SaveChangesAsync(ct);
    }
}
