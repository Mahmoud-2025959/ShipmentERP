using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Sales;

/// <summary>Field names and sizes of <see cref="SalesOrder"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class SalesOrderFields
{
    public static readonly TextField Number = TextField.Of<SalesOrder>(nameof(SalesOrder.Number), FieldLengths.DocumentNumber);
    public static readonly TextField Currency = TextField.Of<SalesOrder>(nameof(SalesOrder.Currency), FieldLengths.CurrencyCode);
    public static readonly TextField CancellationReason = TextField.Of<SalesOrder>(nameof(SalesOrder.CancellationReason), FieldLengths.LongText);
}
