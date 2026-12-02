namespace ShipmentERP.Domain.Procurement;

/// <summary>Operations whose allowed status is checked on a purchase order; used in error messages instead of free text.</summary>
public enum PurchaseOrderOperation
{
    Submit = 1,
    Approve = 2,
    Reject = 3,
    Cancel = 4
}
