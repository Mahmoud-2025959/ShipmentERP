using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Procurement;

public static class PurchaseRequestErrors
{
    public static readonly Error NotAcceptingQuotations = Error.For<PurchaseRequest>(
        nameof(NotAcceptingQuotations), "Quotations can only be added while the purchase request is open or quoted.");

    public static readonly Error DuplicateVendorQuotation = Error.For<PurchaseRequest>(
        nameof(DuplicateVendorQuotation), "This vendor already quoted for the purchase request.");

    public static readonly Error QuotationNotFound = Error.For<PurchaseRequest>(
        nameof(QuotationNotFound), "Vendor quotation not found on this purchase request.");

    public static readonly Error QuotationExpired = Error.For<PurchaseRequest>(
        nameof(QuotationExpired), "The selected vendor quotation is no longer valid.");

    public static readonly Error QuotationValidityInPast = Error.For<PurchaseRequest>(
        nameof(QuotationValidityInPast), "A vendor quotation must be valid at least until today.");

    public static Error InvalidStatus(PurchaseRequestStatus status) => Error.For<PurchaseRequest>(
        nameof(InvalidStatus), $"The purchase request is {status} and cannot be changed this way.");

    public static Error VendorNotACarrier(string vendorCode) => Error.For<PurchaseRequest>(
        nameof(VendorNotACarrier), $"Vendor {vendorCode} is not a carrier.");
}

public static class PurchaseOrderErrors
{
    public static Error InvalidStatus(PurchaseOrderOperation operation, PurchaseOrderStatus status) => Error.For<PurchaseOrder>(
        nameof(InvalidStatus), $"Cannot {operation.ToString().ToLowerInvariant()} a purchase order in status {status}.");
}
