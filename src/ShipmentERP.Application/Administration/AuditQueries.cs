using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Administration;

public sealed record AuditLogDto(
    long Id, DateTime TimestampUtc, string? UserName, AuditAction Action, string EntityName, string EntityId,
    string? ChangedColumns, string? OldValues, string? NewValues);

public sealed record GetAuditLogsQuery(
    string? EntityName, string? EntityId, string? UserName, DateTime? FromUtc, DateTime? ToUtc, int Page = 1, int PageSize = 50)
    : IRequest<PagedResult<AuditLogDto>>;

internal sealed class GetAuditLogsHandler : IRequestHandler<GetAuditLogsQuery, PagedResult<AuditLogDto>>
{
    private readonly IApplicationDbContext _db;

    public GetAuditLogsHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<AuditLogDto>> Handle(GetAuditLogsQuery request, CancellationToken ct)
    {
        var logs = _db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.EntityName)) logs = logs.Where(l => l.EntityName == request.EntityName);
        if (!string.IsNullOrWhiteSpace(request.EntityId)) logs = logs.Where(l => l.EntityId == request.EntityId);
        if (!string.IsNullOrWhiteSpace(request.UserName)) logs = logs.Where(l => l.UserName == request.UserName);
        if (request.FromUtc.HasValue) logs = logs.Where(l => l.TimestampUtc >= request.FromUtc);
        if (request.ToUtc.HasValue) logs = logs.Where(l => l.TimestampUtc <= request.ToUtc);

        return logs.OrderByDescending(l => l.Id)
            .Select(l => new AuditLogDto(l.Id, l.TimestampUtc, l.UserName, l.Action, l.EntityName, l.EntityId, l.ChangedColumns, l.OldValues, l.NewValues))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
