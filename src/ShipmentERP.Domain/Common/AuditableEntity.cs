namespace ShipmentERP.Domain.Common;

/// <summary>
/// Entity whose creation/modification metadata is stamped automatically by the persistence layer.
/// </summary>
public abstract class AuditableEntity : Entity
{
    public DateTime CreatedAtUtc { get; private set; }
    public string? CreatedBy { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public string? UpdatedBy { get; private set; }
}
