using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Warehousing;

/// <summary>An immutable stock change of an <see cref="InventoryItem"/>: receipt (+), dispatch, damage or loss (−).</summary>
public sealed class InventoryMovement : Entity
{
    public Guid InventoryItemId { get; private set; }
    public InventoryMovementType Type { get; private set; }
    /// <summary>Signed change of the quantity on hand.</summary>
    public decimal QuantityChange { get; private set; }
    public Guid? ShipmentId { get; private set; }
    public string? Reference { get; private set; }
    public string? Reason { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }

    private InventoryMovement() { }

    internal InventoryMovement(
        Guid inventoryItemId, InventoryMovementType type, decimal quantityChange, Guid? shipmentId, string? reference, string? reason, DateTime occurredAtUtc)
    {
        InventoryItemId = inventoryItemId;
        Type = type;
        QuantityChange = quantityChange;
        ShipmentId = shipmentId;
        Reference = Guard.Optional(reference, InventoryMovementFields.Reference);
        Reason = Guard.Optional(reason, InventoryMovementFields.Reason);
        OccurredAtUtc = occurredAtUtc;
    }
}
