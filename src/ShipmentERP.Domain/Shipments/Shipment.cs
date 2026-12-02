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
            throw new BusinessRuleException(ShipmentErrors.OrderNotConfirmed);
        if (plannedDeliveryDate < plannedPickupDate)
            throw new BusinessRuleException(ShipmentErrors.InvalidDates);

        var shipment = new Shipment
        {
            Number = Guard.NotEmpty(number, ShipmentFields.Number),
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
        shipment.Track(ShipmentStatus.Created, null, ShipmentTrackingNotes.CreatedFromOrder(order.Number), nowUtc);
        shipment.Raise(new ShipmentCreated(shipment.Id, shipment.Number, order.Id, shipment.CustomerId));
        return shipment;
    }

    /// <summary>Records which warehouse the goods leave from (result of the availability check).</summary>
    public void AllocateWarehouse(Guid warehouseId)
    {
        if (Status is not (ShipmentStatus.Created or ShipmentStatus.AwaitingCarrier or ShipmentStatus.Scheduled))
            throw new BusinessRuleException(ShipmentErrors.WarehouseAfterDispatch);
        OriginWarehouseId = Guard.NotEmpty(warehouseId, ShipmentFields.OriginWarehouseId);
    }

    /// <summary>No own fleet capacity: Procurement must source an external carrier.</summary>
    public void RequireExternalCarrier(string reason, DateTime nowUtc)
    {
        MoveTo(ShipmentStatus.AwaitingCarrier, null, Guard.NotEmpty(reason, ShipmentFields.ExternalCarrierReason), nowUtc);
        RequiresExternalCarrier = true;
        Raise(new ShipmentRequiresExternalCarrier(Id, Number, Origin.City, Destination.City, Cargo.WeightKg, PlannedPickupDate));
    }

    public ShipmentAssignment Assign(Guid? carrierVendorId, Guid driverId, string? vehiclePlate, DateTime nowUtc)
    {
        if (RequiresExternalCarrier && carrierVendorId is null)
            throw new BusinessRuleException(ShipmentErrors.CarrierRequired);

        var previous = ActiveAssignment;
        previous?.Release(nowUtc);

        var assignment = new ShipmentAssignment(Id, carrierVendorId, driverId, vehiclePlate, nowUtc);
        _assignments.Add(assignment);

        MoveTo(ShipmentStatus.Scheduled, null, previous is null ? ShipmentTrackingNotes.Assigned : ShipmentTrackingNotes.Reassigned, nowUtc);
        Raise(new ShipmentAssigned(Id, Number, carrierVendorId, driverId, previous?.DriverId));
        return assignment;
    }

    public void Dispatch(string? location, DateTime nowUtc)
    {
        if (ActiveAssignment is null)
            throw new BusinessRuleException(ShipmentErrors.NotAssigned);
        if (OriginWarehouseId is null)
            throw new BusinessRuleException(ShipmentErrors.NoWarehouse);

        MoveTo(ShipmentStatus.Dispatched, location, ShipmentTrackingNotes.Dispatched, nowUtc);
        DispatchedAtUtc = nowUtc;
        Raise(new ShipmentDispatched(Id, Number, OriginWarehouseId.Value, nowUtc));
    }

    public void MarkInTransit(string? location, string? note, DateTime nowUtc)
    {
        MoveTo(ShipmentStatus.InTransit, location, note ?? ShipmentTrackingNotes.InTransit, nowUtc);
        DelayReason = null;
    }

    public void MarkOutForDelivery(string? location, DateTime nowUtc) =>
        MoveTo(ShipmentStatus.OutForDelivery, location, ShipmentTrackingNotes.OutForDelivery, nowUtc);

    public void ReportDelay(string reason, string? location, DateOnly? newPlannedDeliveryDate, DateTime nowUtc)
    {
        var text = Guard.NotEmpty(reason, ShipmentFields.DelayReason);
        MoveTo(ShipmentStatus.Delayed, location, text, nowUtc);
        DelayReason = text;

        if (newPlannedDeliveryDate.HasValue && newPlannedDeliveryDate.Value > PlannedDeliveryDate)
            PlannedDeliveryDate = newPlannedDeliveryDate.Value;

        Raise(new ShipmentDelayed(Id, Number, ActiveAssignment?.CarrierVendorId, text, PlannedDeliveryDate));
    }

    public void ConfirmDelivery(string receivedByName, string? proofOfDeliveryReference, string? location, DateTime nowUtc)
    {
        var receiver = Guard.NotEmpty(receivedByName, ShipmentFields.ReceivedByName);
        MoveTo(ShipmentStatus.Delivered, location, ShipmentTrackingNotes.Delivered(receiver), nowUtc);

        ReceivedByName = receiver;
        ProofOfDeliveryReference = Guard.Optional(proofOfDeliveryReference, ShipmentFields.ProofOfDeliveryReference);
        DeliveredAtUtc = nowUtc;
        ActiveAssignment?.Release(nowUtc);

        Raise(new ShipmentDelivered(Id, Number, SalesOrderId, CustomerId, nowUtc, IsLate));
    }

    public void Cancel(string reason, DateTime nowUtc)
    {
        var text = Guard.NotEmpty(reason, ShipmentFields.CancellationReason);
        MoveTo(ShipmentStatus.Cancelled, null, text, nowUtc);
        CancellationReason = text;
        ActiveAssignment?.Release(nowUtc);
    }

    private void MoveTo(ShipmentStatus target, string? location, string? note, DateTime nowUtc)
    {
        if (!ShipmentLifecycle.CanMove(Status, target))
            throw new BusinessRuleException(ShipmentErrors.InvalidTransition(Status, target));

        var from = Status;
        Status = target;
        Track(target, location, note, nowUtc);

        if (from != target)
            Raise(new ShipmentStatusChanged(Id, Number, CustomerId, from, target, location, nowUtc));
    }

    private void Track(ShipmentStatus status, string? location, string? note, DateTime nowUtc) =>
        _trackingEvents.Add(new ShipmentTracking(Id, status, location, note, nowUtc));
}
