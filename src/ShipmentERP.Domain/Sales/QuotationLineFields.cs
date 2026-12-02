using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Sales;

/// <summary>Field names and sizes of <see cref="QuotationLine"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class QuotationLineFields
{
    public static readonly TextField Description = TextField.Of<QuotationLine>(nameof(QuotationLine.Description), FieldLengths.LineDescription);
    public static readonly Field Quantity = Field.Of<QuotationLine>(nameof(QuotationLine.Quantity));
    public static readonly Field UnitPrice = Field.Of<QuotationLine>(nameof(QuotationLine.UnitPrice));
}
