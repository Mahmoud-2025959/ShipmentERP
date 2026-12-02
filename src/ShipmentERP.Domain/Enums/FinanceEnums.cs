namespace ShipmentERP.Domain.Enums;

public enum CustomerInvoiceStatus
{
    Issued = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Cancelled = 4
}

public enum VendorInvoiceStatus
{
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    PartiallyPaid = 4,
    Paid = 5
}

public enum PaymentDirection
{
    /// <summary>Money received from a customer.</summary>
    Incoming = 1,
    /// <summary>Money paid to a vendor.</summary>
    Outgoing = 2
}

public enum PaymentMethod
{
    BankTransfer = 1,
    Cash = 2,
    Cheque = 3,
    Card = 4
}

public enum ExpenseCategory
{
    Fuel = 1,
    Tolls = 2,
    Handling = 3,
    Storage = 4,
    Customs = 5,
    Other = 99
}
