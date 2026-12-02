using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Application.Common.Validation;
using ShipmentERP.Application.Common;

namespace ShipmentERP.Application.Approvals;

public sealed record RejectRequestCommand(Guid ApprovalRequestId, string Comment) : IRequest<ApprovalStatus>;

internal sealed class RejectRequestValidator : AbstractValidator<RejectRequestCommand>
{
    public RejectRequestValidator()
    {
        RuleFor(x => x.Comment)
            .NotEmpty().WithMessage(ValidationMessages.RejectionReasonRequired)
            .MaximumLength(ApprovalRequestFields.DecisionComment.MaxLength);
    }
}

internal sealed class RejectRequestHandler : IRequestHandler<RejectRequestCommand, ApprovalStatus>
{
    private readonly IApproverAuthorization _authorization;
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public RejectRequestHandler(IApproverAuthorization authorization, IApplicationDbContext db, TimeProvider timeProvider)
    {
        _authorization = authorization;
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<ApprovalStatus> Handle(RejectRequestCommand request, CancellationToken ct)
    {
        var decision = await _authorization.AuthorizeAsync(request.ApprovalRequestId, ct);
        decision.Request.Reject(decision.ApproverId, request.Comment, _timeProvider.UtcNow());
        await _db.SaveChangesAsync(ct);
        return decision.Request.Status;
    }
}
