using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Shipments;

public sealed class ShipmentAssignment : Entity
{
    public Guid ShipmentId { get; private set; }
    /// <summary>Null when the company's own fleet handles the shipment.</summary>
    public Guid? CarrierVendorId { get; private set; }
    public Guid DriverId { get; private set; }
    public string? VehiclePlate { get; private set; }
    public DateTime AssignedAtUtc { get; private set; }
    public DateTime? ReleasedAtUtc { get; private set; }
    public bool IsActive { get; private set; }

    private ShipmentAssignment() { }

    internal ShipmentAssignment(Guid shipmentId, Guid? carrierVendorId, Guid driverId, string? vehiclePlate, DateTime assignedAtUtc)
    {
        ShipmentId = shipmentId;
        CarrierVendorId = carrierVendorId;
        DriverId = Guard.NotEmpty(driverId, ShipmentAssignmentFields.DriverId);
        VehiclePlate = Guard.Optional(vehiclePlate, ShipmentAssignmentFields.VehiclePlate);
        AssignedAtUtc = assignedAtUtc;
        IsActive = true;
    }

    internal void Release(DateTime nowUtc)
    {
        if (!IsActive) return;
        IsActive = false;
        ReleasedAtUtc = nowUtc;
    }
}
