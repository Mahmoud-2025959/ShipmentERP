using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Sales;

public static class ShipmentRequestErrors
{
    public static readonly Error SameRoute = Error.For<ShipmentRequest>(
        nameof(SameRoute), "Origin and destination cannot be the same.");

    public static readonly Error Cancelled = Error.For<ShipmentRequest>(
        nameof(Cancelled), "Cannot quote a cancelled request.");

    public static readonly Error AlreadyQuoted = Error.For<ShipmentRequest>(
        nameof(AlreadyQuoted), "A quoted request cannot be cancelled; cancel the quotation instead.");

    public static readonly Error ContactMismatch = Error.For<ShipmentRequest>(
        nameof(ContactMismatch), "The contact does not belong to this customer.");
}

public static class QuotationErrors
{
    public static readonly Error LineNotFound = Error.For<Quotation>(
        nameof(LineNotFound), "Quotation line not found.");

    public static readonly Error NoLines = Error.For<Quotation>(
        nameof(NoLines), "A quotation must have at least one line before submission.");

    public static readonly Error Expired = Error.For<Quotation>(
        nameof(Expired), "Quotation validity date has passed.");

    public static Error NotEditable(QuotationStatus status) => Error.For<Quotation>(
        nameof(NotEditable), $"Quotation is {status} and cannot be changed.");

    public static Error InvalidStatus(QuotationOperation operation, QuotationStatus status) => Error.For<Quotation>(
        nameof(InvalidStatus), $"Cannot {operation.ToString().ToLowerInvariant()} a quotation in status {status}.");
}

public static class SalesOrderErrors
{
    public static readonly Error RequestMismatch = Error.For<SalesOrder>(
        nameof(RequestMismatch), "Quotation does not belong to this shipment request.");

    public static readonly Error QuotationNotApproved = Error.For<SalesOrder>(
        nameof(QuotationNotApproved), "Only an approved quotation can become a sales order.");

    public static Error InvalidStatus(SalesOrderOperation operation, SalesOrderStatus status) => Error.For<SalesOrder>(
        nameof(InvalidStatus), $"Cannot {operation.ToString().ToLowerInvariant()} a sales order in status {status}.");
}
