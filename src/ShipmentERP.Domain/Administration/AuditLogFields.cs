using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Administration;

/// <summary>Field names and sizes of <see cref="AuditLog"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class AuditLogFields
{
    public static readonly TextField UserId = TextField.Of<AuditLog>(nameof(AuditLog.UserId), FieldLengths.Identifier);
    public static readonly TextField UserName = TextField.Of<AuditLog>(nameof(AuditLog.UserName), FieldLengths.UserName);
    public static readonly TextField EntityName = TextField.Of<AuditLog>(nameof(AuditLog.EntityName), FieldLengths.ShortName);
    public static readonly TextField EntityId = TextField.Of<AuditLog>(nameof(AuditLog.EntityId), FieldLengths.Identifier);
    public static readonly TextField ChangedColumns = TextField.Of<AuditLog>(nameof(AuditLog.ChangedColumns), FieldLengths.ChangedColumns);
    public static readonly TextField TraceId = TextField.Of<AuditLog>(nameof(AuditLog.TraceId), FieldLengths.Identifier);
}
