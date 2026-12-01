using ShipmentERP.Domain.Enums;
namespace ShipmentERP.Domain.Shipments;

/// <summary>The shipment lifecycle as an explicit state machine.</summary>
public static class ShipmentLifecycle
{
    private static readonly Dictionary<ShipmentStatus, ShipmentStatus[]> Allowed = new()
    {
        [ShipmentStatus.Created] = new[] { ShipmentStatus.AwaitingCarrier, ShipmentStatus.Scheduled, ShipmentStatus.Cancelled },
        [ShipmentStatus.AwaitingCarrier] = new[] { ShipmentStatus.Scheduled, ShipmentStatus.Cancelled },
        [ShipmentStatus.Scheduled] = new[] { ShipmentStatus.Scheduled, ShipmentStatus.Dispatched, ShipmentStatus.Cancelled },
        [ShipmentStatus.Dispatched] = new[] { ShipmentStatus.InTransit, ShipmentStatus.Delayed },
        [ShipmentStatus.InTransit] = new[] { ShipmentStatus.OutForDelivery, ShipmentStatus.Delayed },
        [ShipmentStatus.Delayed] = new[] { ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery },
        [ShipmentStatus.OutForDelivery] = new[] { ShipmentStatus.Delivered, ShipmentStatus.Delayed },
        [ShipmentStatus.Delivered] = Array.Empty<ShipmentStatus>(),
        [ShipmentStatus.Cancelled] = Array.Empty<ShipmentStatus>()
    };

    public static bool CanMove(ShipmentStatus from, ShipmentStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    public static IReadOnlyCollection<ShipmentStatus> NextStatuses(ShipmentStatus from) =>
        Allowed.TryGetValue(from, out var targets) ? targets : Array.Empty<ShipmentStatus>();

    public static bool IsTerminal(ShipmentStatus status) =>
        status is ShipmentStatus.Delivered or ShipmentStatus.Cancelled;

    public static bool IsInProgress(ShipmentStatus status) =>
        status is ShipmentStatus.Dispatched or ShipmentStatus.InTransit or ShipmentStatus.Delayed or ShipmentStatus.OutForDelivery;
}
