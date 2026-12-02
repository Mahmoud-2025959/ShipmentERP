using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Finance;

public static class InvoiceErrors
{
    public static readonly Error DueBeforeIssue = Error.For<Invoice>(
        nameof(DueBeforeIssue), "The due date cannot be before the invoice date.");

    public static Error Overpayment(decimal outstanding, string currency) => Error.For<Invoice>(
        nameof(Overpayment), $"The payment exceeds the outstanding amount of {outstanding} {currency}.");

    public static Error CurrencyMismatch(string expected, string actual) => Error.For<Invoice>(
        nameof(CurrencyMismatch), $"The payment is in {actual} but the invoice is in {expected}.");
}

public static class CustomerInvoiceErrors
{
    public static readonly Error ShipmentNotDelivered = Error.For<CustomerInvoice>(
        nameof(ShipmentNotDelivered), "A customer invoice can only be issued for a delivered shipment.");

    public static Error NotPayable(CustomerInvoiceStatus status) => Error.For<CustomerInvoice>(
        nameof(NotPayable), $"A {status} invoice cannot receive payments.");

    public static Error CannotCancel(CustomerInvoiceStatus status) => Error.For<CustomerInvoice>(
        nameof(CannotCancel), $"Only an issued invoice without payments can be cancelled (current status: {status}).");
}

public static class VendorInvoiceErrors
{
    public static readonly Error PurchaseOrderNotApproved = Error.For<VendorInvoice>(
        nameof(PurchaseOrderNotApproved), "A vendor invoice can only be recorded against an approved purchase order.");

    public static Error ExceedsPurchaseOrder(decimal orderAmount, string currency) => Error.For<VendorInvoice>(
        nameof(ExceedsPurchaseOrder), $"The invoice exceeds the purchase order amount of {orderAmount} {currency}.");

    public static Error DuplicateVendorReference(string vendorReference) => Error.For<VendorInvoice>(
        nameof(DuplicateVendorReference), $"Vendor invoice {vendorReference} was already recorded.");

    public static Error InvalidStatus(VendorInvoiceOperation operation, VendorInvoiceStatus status) => Error.For<VendorInvoice>(
        nameof(InvalidStatus), $"Cannot {operation.ToString().ToLowerInvariant()} a vendor invoice in status {status}.");
}
