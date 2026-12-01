using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Shipments;

/// <summary>Immutable tracking history entry — the traceable lifecycle of a shipment.</summary>
public sealed class ShipmentTracking : Entity
{
    public Guid ShipmentId { get; private set; }
    public ShipmentStatus Status { get; private set; }
    public string? Location { get; private set; }
    public string? Note { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }

    private ShipmentTracking() { }

    internal ShipmentTracking(Guid shipmentId, ShipmentStatus status, string? location, string? note, DateTime occurredAtUtc)
    {
        ShipmentId = shipmentId;
        Status = status;
        Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim();
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        OccurredAtUtc = occurredAtUtc;
    }
}
