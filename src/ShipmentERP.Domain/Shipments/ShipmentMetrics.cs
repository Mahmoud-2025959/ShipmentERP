using System.Linq.Expressions;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Shipments;

/// <summary>
/// Business definitions of the shipment KPIs. Reporting applies them; it never re-defines what "in progress" or
/// "delayed" means, so dashboards, drill-downs and exports always agree with Operations.
/// </summary>
public static class ShipmentMetrics
{
    /// <summary>The goods have left the warehouse and are not delivered yet.</summary>
    public static readonly IReadOnlyCollection<ShipmentStatus> InProgressStatuses = new[]
    {
        ShipmentStatus.Dispatched, ShipmentStatus.InTransit, ShipmentStatus.Delayed, ShipmentStatus.OutForDelivery
    };

    /// <summary>Not finished yet (neither delivered nor cancelled).</summary>
    public static readonly IReadOnlyCollection<ShipmentStatus> OpenStatuses = new[]
    {
        ShipmentStatus.Created, ShipmentStatus.AwaitingCarrier, ShipmentStatus.Scheduled,
        ShipmentStatus.Dispatched, ShipmentStatus.InTransit, ShipmentStatus.Delayed, ShipmentStatus.OutForDelivery
    };

    /// <summary>Delayed today: reported as delayed, or still open after its planned delivery date.</summary>
    public static Expression<Func<Shipment, bool>> DelayedOn(DateOnly today) =>
        s => s.Status == ShipmentStatus.Delayed || (OpenStatuses.Contains(s.Status) && s.PlannedDeliveryDate < today);

    /// <summary>Delivered after its planned delivery date.</summary>
    public static bool IsLateDelivery(DateTime deliveredAtUtc, DateOnly plannedDeliveryDate) =>
        DateOnly.FromDateTime(deliveredAtUtc) > plannedDeliveryDate;
}
