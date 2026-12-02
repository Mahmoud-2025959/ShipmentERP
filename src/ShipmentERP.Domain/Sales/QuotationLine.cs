using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Sales;

public sealed class QuotationLine : Entity
{
    public Guid QuotationId { get; private set; }
    public ChargeType ChargeType { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineTotal { get; private set; }

    private QuotationLine() { }

    internal QuotationLine(Guid quotationId, ChargeType chargeType, string description, decimal quantity, decimal unitPrice)
    {
        QuotationId = quotationId;
        ChargeType = chargeType;
        Description = Guard.NotEmpty(description, QuotationLineFields.Description);
        Quantity = Guard.Positive(quantity, QuotationLineFields.Quantity);
        UnitPrice = Guard.NotNegative(unitPrice, QuotationLineFields.UnitPrice);
        LineTotal = Math.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);
    }
}
