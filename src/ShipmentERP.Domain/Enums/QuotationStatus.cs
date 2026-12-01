namespace ShipmentERP.Domain.Enums;

public enum QuotationStatus
{
    Draft = 1,
    PendingApproval = 2,
    Approved = 3,
    Rejected = 4,
    ConvertedToOrder = 5,
    Cancelled = 6
}
