using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Domain.Shipments;

/// <summary>Operational shipment owned by Operations. Every status change is recorded in <see cref="TrackingEvents"/>.</summary>
public sealed class Shipment : AuditableEntity
{
    private readonly List<ShipmentTracking> _trackingEvents = new();
    private readonly List<ShipmentAssignment> _assignments = new();

    public string Number { get; private set; } = default!;
    public Guid SalesOrderId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Address Origin { get; private set; } = default!;
    public Address Destination { get; private set; } = default!;
    public Cargo Cargo { get; private set; } = default!;
    public DateOnly PlannedPickupDate { get; private set; }
    public DateOnly PlannedDeliveryDate { get; private set; }
    public DateTime? DispatchedAtUtc { get; private set; }
    public DateTime? DeliveredAtUtc { get; private set; }
    public ShipmentStatus Status { get; private set; }
    public bool RequiresExternalCarrier { get; private set; }
    public Guid? OriginWarehouseId { get; private set; }
    public string? DelayReason { get; private set; }
    public string? ReceivedByName { get; private set; }
    public string? ProofOfDeliveryReference { get; private set; }
    public string? CancellationReason { get; private set; }

    public IReadOnlyCollection<ShipmentTracking> TrackingEvents => _trackingEvents.AsReadOnly();
    public IReadOnlyCollection<ShipmentAssignment> Assignments => _assignments.AsReadOnly();
    public ShipmentAssignment? ActiveAssignment => _assignments.SingleOrDefault(a => a.IsActive);

    /// <summary>Delivered after the planned date. Used by operations and vendor KPIs.</summary>
    public bool IsLate => DeliveredAtUtc.HasValue && DateOnly.FromDateTime(DeliveredAtUtc.Value) > PlannedDeliveryDate;

    private Shipment() { }

    public static Shipment CreateFromSalesOrder(
        SalesOrder order, string number, DateOnly plannedPickupDate, DateOnly plannedDeliveryDate, DateTime nowUtc)
    {
        if (order.Status != SalesOrderStatus.Confirmed)
            throw new BusinessRuleException("Shipment.OrderNotConfirmed", "A shipment can only be created from a confirmed sales order.");
        if (plannedDeliveryDate < plannedPickupDate)
            throw new BusinessRuleException("Shipment.InvalidDates", "Planned delivery cannot be before planned pickup.");

        var shipment = new Shipment
        {
            Number = Guard.NotEmpty(number, "Shipment.Number", 30),
            SalesOrderId = order.Id,
            CustomerId = order.CustomerId,
            Origin = order.Origin with { },
            Destination = order.Destination with { },
            Cargo = order.Cargo with { },
            PlannedPickupDate = plannedPickupDate,
            PlannedDeliveryDate = plannedDeliveryDate,
            Status = ShipmentStatus.Created
        };

        order.StartFulfillment();
        shipment.Track(ShipmentStatus.Created, null, $"Created from sales order {order.Number}", nowUtc);
        shipment.Raise(new ShipmentCreated(shipment.Id, shipment.Number, order.Id, shipment.CustomerId));
        return shipment;
    }

    /// <summary>Records which warehouse the goods leave from (result of the availability check).</summary>
    public void AllocateWarehouse(Guid warehouseId)
    {
        if (Status is not (ShipmentStatus.Created or ShipmentStatus.AwaitingCarrier or ShipmentStatus.Scheduled))
            throw new BusinessRuleException("Shipment.InvalidStatus", "Warehouse can only be allocated before dispatch.");
        OriginWarehouseId = Guard.NotEmpty(warehouseId, "Shipment.WarehouseId");
    }

    /// <summary>No own fleet capacity: Procurement must source an external carrier.</summary>
    public void RequireExternalCarrier(string reason, DateTime nowUtc)
    {
        MoveTo(ShipmentStatus.AwaitingCarrier, null, Guard.NotEmpty(reason, "Shipment.Reason", 500), nowUtc);
        RequiresExternalCarrier = true;
        Raise(new ShipmentRequiresExternalCarrier(Id, Number, Origin.City, Destination.City, Cargo.WeightKg, PlannedPickupDate));
    }

    public ShipmentAssignment Assign(Guid? carrierVendorId, Guid driverId, string? vehiclePlate, DateTime nowUtc)
    {
        if (RequiresExternalCarrier && carrierVendorId is null)
            throw new BusinessRuleException("Shipment.CarrierRequired", "This shipment requires an external carrier.");

        var previous = ActiveAssignment;
        previous?.Release(nowUtc);

        var assignment = new ShipmentAssignment(Id, carrierVendorId, driverId, vehiclePlate, nowUtc);
        _assignments.Add(assignment);

        MoveTo(ShipmentStatus.Scheduled, null, previous is null ? "Carrier and driver assigned" : "Re-assigned", nowUtc);
        Raise(new ShipmentAssigned(Id, Number, carrierVendorId, driverId, previous?.DriverId));
        return assignment;
    }

    public void Dispatch(string? location, DateTime nowUtc)
    {
        if (ActiveAssignment is null)
            throw new BusinessRuleException("Shipment.NotAssigned", "Assign a driver before dispatching.");
        if (OriginWarehouseId is null)
            throw new BusinessRuleException("Shipment.NoWarehouse", "Allocate an origin warehouse before dispatching.");

        MoveTo(ShipmentStatus.Dispatched, location, "Dispatched from warehouse", nowUtc);
        DispatchedAtUtc = nowUtc;
        Raise(new ShipmentDispatched(Id, Number, OriginWarehouseId.Value, nowUtc));
    }

    public void MarkInTransit(string? location, string? note, DateTime nowUtc)
    {
        MoveTo(ShipmentStatus.InTransit, location, note ?? "In transit", nowUtc);
        DelayReason = null;
    }

    public void MarkOutForDelivery(string? location, DateTime nowUtc) =>
        MoveTo(ShipmentStatus.OutForDelivery, location, "Out for delivery", nowUtc);

    public void ReportDelay(string reason, string? location, DateOnly? newPlannedDeliveryDate, DateTime nowUtc)
    {
        var text = Guard.NotEmpty(reason, "Shipment.DelayReason", 500);
        MoveTo(ShipmentStatus.Delayed, location, text, nowUtc);
        DelayReason = text;

        if (newPlannedDeliveryDate.HasValue && newPlannedDeliveryDate.Value > PlannedDeliveryDate)
            PlannedDeliveryDate = newPlannedDeliveryDate.Value;

        Raise(new ShipmentDelayed(Id, Number, ActiveAssignment?.CarrierVendorId, text, PlannedDeliveryDate));
    }

    public void ConfirmDelivery(string receivedByName, string? proofOfDeliveryReference, string? location, DateTime nowUtc)
    {
        var receiver = Guard.NotEmpty(receivedByName, "Shipment.ReceivedBy", 150);
        MoveTo(ShipmentStatus.Delivered, location, $"Delivered, received by {receiver}", nowUtc);

        ReceivedByName = receiver;
        ProofOfDeliveryReference = Guard.Optional(proofOfDeliveryReference, "Shipment.ProofOfDelivery", 200);
        DeliveredAtUtc = nowUtc;
        ActiveAssignment?.Release(nowUtc);

        Raise(new ShipmentDelivered(Id, Number, SalesOrderId, CustomerId, nowUtc, IsLate));
    }

    public void Cancel(string reason, DateTime nowUtc)
    {
        var text = Guard.NotEmpty(reason, "Shipment.CancellationReason", 500);
        MoveTo(ShipmentStatus.Cancelled, null, text, nowUtc);
        CancellationReason = text;
        ActiveAssignment?.Release(nowUtc);
    }

    private void MoveTo(ShipmentStatus target, string? location, string? note, DateTime nowUtc)
    {
        if (!ShipmentLifecycle.CanMove(Status, target))
            throw new BusinessRuleException("Shipment.InvalidTransition", $"Shipment cannot move from {Status} to {target}.");

        var from = Status;
        Status = target;
        Track(target, location, note, nowUtc);

        if (from != target)
            Raise(new ShipmentStatusChanged(Id, Number, CustomerId, from, target, location, nowUtc));
    }

    private void Track(ShipmentStatus status, string? location, string? note, DateTime nowUtc) =>
        _trackingEvents.Add(new ShipmentTracking(Id, status, location, note, nowUtc));
}
