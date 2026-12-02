namespace ShipmentERP.Domain.Finance;

/// <summary>Operations whose allowed status is checked on a vendor invoice; used in error messages instead of free text.</summary>
public enum VendorInvoiceOperation
{
    Approve = 1,
    Reject = 2,
    Pay = 3
}
