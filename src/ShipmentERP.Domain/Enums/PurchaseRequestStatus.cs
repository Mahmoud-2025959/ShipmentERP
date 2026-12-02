namespace ShipmentERP.Domain.Enums;

public enum PurchaseRequestStatus
{
    /// <summary>Waiting for carrier quotations.</summary>
    Open = 1,
    /// <summary>At least one quotation received.</summary>
    Quoted = 2,
    /// <summary>A quotation was selected and turned into a purchase order.</summary>
    Ordered = 3,
    Cancelled = 4
}
