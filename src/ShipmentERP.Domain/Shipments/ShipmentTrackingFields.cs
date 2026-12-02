using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Shipments;

/// <summary>Field names and sizes of <see cref="ShipmentTracking"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class ShipmentTrackingFields
{
    public static readonly TextField Location = TextField.Of<ShipmentTracking>(nameof(ShipmentTracking.Location), FieldLengths.Location);
    public static readonly TextField Note = TextField.Of<ShipmentTracking>(nameof(ShipmentTracking.Note), FieldLengths.LongText);
}
