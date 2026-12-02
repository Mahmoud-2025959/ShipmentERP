using System.Globalization;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Notifications;

public sealed record NotificationMessage(string Subject, string Body);

/// <summary>Subjects and bodies of the e-mails the ERP sends, one method per business event.</summary>
internal static class NotificationTexts
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string AmountFormat = "N2";

    public static NotificationMessage ShipmentStatusChanged(string shipmentNumber, ShipmentStatus status, string? location) =>
        new($"Shipment {shipmentNumber}: {status}",
            $"Your shipment {shipmentNumber} is now {status}{LocationSuffix(location)}.");

    public static NotificationMessage ShipmentDelivered(string shipmentNumber, DateTime deliveredAtUtc) =>
        new($"Shipment {shipmentNumber} delivered",
            $"Your shipment {shipmentNumber} was delivered on {deliveredAtUtc.ToString(DateFormat, CultureInfo.InvariantCulture)}. Thank you for choosing us.");

    public static NotificationMessage ShipmentDelayed(string shipmentNumber, string reason, DateOnly newPlannedDeliveryDate) =>
        new($"Shipment {shipmentNumber} delayed",
            $"Your shipment {shipmentNumber} is delayed ({reason}). New planned delivery date: " +
            $"{newPlannedDeliveryDate.ToString(DateFormat, CultureInfo.InvariantCulture)}.");

    public static NotificationMessage ApprovalRequested(ApprovableDocumentType documentType, string documentNumber) =>
        new($"Approval needed: {documentType} {documentNumber}",
            $"{documentType} {documentNumber} is waiting for your approval in ShipmentERP.");

    public static NotificationMessage CustomerInvoiceIssued(string invoiceNumber, decimal total, string currency, DateOnly dueDate) =>
        new($"Invoice {invoiceNumber}",
            $"Invoice {invoiceNumber} for {total.ToString(AmountFormat, CultureInfo.InvariantCulture)} {currency} has been issued. " +
            $"Due date: {dueDate.ToString(DateFormat, CultureInfo.InvariantCulture)}.");

    private static string LocationSuffix(string? location) => string.IsNullOrWhiteSpace(location) ? string.Empty : $" ({location})";
}
