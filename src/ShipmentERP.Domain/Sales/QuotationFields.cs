using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Sales;

/// <summary>Field names and sizes of <see cref="Quotation"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class QuotationFields
{
    public static readonly TextField Number = TextField.Of<Quotation>(nameof(Quotation.Number), FieldLengths.DocumentNumber);
    public static readonly TextField Currency = TextField.Of<Quotation>(nameof(Quotation.Currency), FieldLengths.CurrencyCode);
    public static readonly TextField RejectionReason = TextField.Of<Quotation>(nameof(Quotation.RejectionReason), FieldLengths.LongText);
    public static readonly Field TaxRate = Field.Of<Quotation>(nameof(Quotation.TaxRate));
}
