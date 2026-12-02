namespace ShipmentERP.Domain.Sales;

/// <summary>Operations whose allowed status is checked on a quotation; used in error messages instead of free text.</summary>
public enum QuotationOperation
{
    Approve = 1,
    Reject = 2,
    Revise = 3,
    Convert = 4,
    Cancel = 5
}
