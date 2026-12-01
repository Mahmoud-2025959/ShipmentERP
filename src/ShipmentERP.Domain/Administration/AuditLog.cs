using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Administration;

/// <summary>
/// Append-only record of a change to a business record. Written automatically by the persistence layer
/// in the same transaction as the change itself, so the audit trail can never miss a committed change.
/// </summary>
public sealed class AuditLog
{
    public long Id { get; private set; }
    public DateTime TimestampUtc { get; private set; }
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }
    public AuditAction Action { get; private set; }
    public string EntityName { get; private set; } = default!;
    public string EntityId { get; private set; } = default!;
    public string? OldValues { get; private set; }
    public string? NewValues { get; private set; }
    public string? ChangedColumns { get; private set; }
    public string? TraceId { get; private set; }

    private AuditLog() { }

    public AuditLog(
        DateTime timestampUtc, string? userId, string? userName, AuditAction action, string entityName, string entityId,
        string? oldValues, string? newValues, string? changedColumns, string? traceId)
    {
        TimestampUtc = timestampUtc;
        UserId = userId;
        UserName = userName;
        Action = action;
        EntityName = entityName;
        EntityId = entityId;
        OldValues = oldValues;
        NewValues = newValues;
        ChangedColumns = changedColumns;
        TraceId = traceId;
    }
}
