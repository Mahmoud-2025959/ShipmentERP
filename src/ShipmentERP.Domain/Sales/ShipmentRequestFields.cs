using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Sales;

/// <summary>Field names and sizes of <see cref="ShipmentRequest"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class ShipmentRequestFields
{
    public static readonly TextField Number = TextField.Of<ShipmentRequest>(nameof(ShipmentRequest.Number), FieldLengths.DocumentNumber);
    public static readonly Field CustomerId = Field.Of<ShipmentRequest>(nameof(ShipmentRequest.CustomerId));
    public static readonly TextField Notes = TextField.Of<ShipmentRequest>(nameof(ShipmentRequest.Notes), FieldLengths.LongText);
}
