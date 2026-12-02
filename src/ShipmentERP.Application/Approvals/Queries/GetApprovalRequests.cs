using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Approvals;
using System.Linq.Expressions;

namespace ShipmentERP.Application.Approvals;

/// <summary>Approval overview for management: everything, optionally filtered.</summary>
public sealed record GetApprovalRequestsQuery(ApprovalStatus? Status, ApprovableDocumentType? DocumentType) : IRequest<IReadOnlyList<ApprovalRequestDto>>;

internal sealed class GetApprovalRequestsHandler : IRequestHandler<GetApprovalRequestsQuery, IReadOnlyList<ApprovalRequestDto>>
{
    /// <summary>The overview shows the most recent requests only; older ones are reached through filters.</summary>
    private const int MaxResults = 200;

    private readonly IApplicationDbContext _db;

    public GetApprovalRequestsHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ApprovalRequestDto>> Handle(GetApprovalRequestsQuery request, CancellationToken ct)
    {
        var query = _db.ApprovalRequests.AsNoTracking();
        if (request.Status.HasValue) query = query.Where(a => a.Status == request.Status);
        if (request.DocumentType.HasValue) query = query.Where(a => a.DocumentType == request.DocumentType);

        return await query
            .OrderByDescending(a => a.RequestedAtUtc)
            .Take(MaxResults)
            .Select(ApprovalRequestProjections.ToDto)
            .ToListAsync(ct);
    }
}
