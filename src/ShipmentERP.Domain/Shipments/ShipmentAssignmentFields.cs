using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Shipments;

/// <summary>Field names and sizes of <see cref="ShipmentAssignment"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class ShipmentAssignmentFields
{
    public static readonly Field DriverId = Field.Of<ShipmentAssignment>(nameof(ShipmentAssignment.DriverId));
    public static readonly TextField VehiclePlate = TextField.Of<ShipmentAssignment>(nameof(ShipmentAssignment.VehiclePlate), FieldLengths.VehiclePlate);
}
