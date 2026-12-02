using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Approvals;
using System.Linq.Expressions;

namespace ShipmentERP.Application.Approvals;

public sealed record GetApprovalRequestQuery(Guid Id) : IRequest<ApprovalRequestDetailsDto>;

internal sealed class GetApprovalRequestHandler : IRequestHandler<GetApprovalRequestQuery, ApprovalRequestDetailsDto>
{
    private readonly IApplicationDbContext _db;

    public GetApprovalRequestHandler(IApplicationDbContext db) => _db = db;

    public async Task<ApprovalRequestDetailsDto> Handle(GetApprovalRequestQuery request, CancellationToken ct)
    {
        var entity = await _db.ApprovalRequests.AsNoTracking()
            .Include(a => a.History)
            .FirstOrDefaultAsync(a => a.Id == request.Id, ct)
            ?? throw NotFoundException.For<ApprovalRequest>(request.Id);

        var history = entity.History
            .OrderBy(h => h.OccurredAtUtc)
            .Select(h => new ApprovalHistoryDto(h.Action, h.ActorUserId, h.Comment, h.OccurredAtUtc))
            .ToList();

        return new ApprovalRequestDetailsDto(ApprovalRequestProjections.Map(entity), history);
    }
}
