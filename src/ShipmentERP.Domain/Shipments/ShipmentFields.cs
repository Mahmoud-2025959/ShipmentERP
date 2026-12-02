using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Shipments;

/// <summary>Field names and sizes of <see cref="Shipment"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class ShipmentFields
{
    public static readonly TextField Number = TextField.Of<Shipment>(nameof(Shipment.Number), FieldLengths.DocumentNumber);
    public static readonly Field OriginWarehouseId = Field.Of<Shipment>(nameof(Shipment.OriginWarehouseId));
    public static readonly TextField ExternalCarrierReason = TextField.Of<Shipment>(nameof(ExternalCarrierReason), FieldLengths.Reason);
    public static readonly TextField DelayReason = TextField.Of<Shipment>(nameof(Shipment.DelayReason), FieldLengths.Reason);
    public static readonly TextField ReceivedByName = TextField.Of<Shipment>(nameof(Shipment.ReceivedByName), FieldLengths.PersonName);
    public static readonly TextField ProofOfDeliveryReference = TextField.Of<Shipment>(nameof(Shipment.ProofOfDeliveryReference), FieldLengths.Reference);
    public static readonly TextField CancellationReason = TextField.Of<Shipment>(nameof(Shipment.CancellationReason), FieldLengths.Reason);
}
