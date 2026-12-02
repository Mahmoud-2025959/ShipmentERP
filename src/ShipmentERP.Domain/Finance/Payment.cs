using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Finance;

/// <summary>An immutable record of money received from a customer or paid to a vendor.</summary>
public sealed class Payment : AuditableEntity
{
    public string Number { get; private set; } = default!;
    public PaymentDirection Direction { get; private set; }
    public Guid? CustomerInvoiceId { get; private set; }
    public Guid? VendorInvoiceId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = default!;
    public PaymentMethod Method { get; private set; }
    public DateOnly PaidOn { get; private set; }
    public string? Reference { get; private set; }

    private Payment() { }

    /// <summary>Records money received and applies it to the customer invoice.</summary>
    public static Payment Receive(
        string number, CustomerInvoice invoice, decimal amount, string currency, PaymentMethod method, DateOnly paidOn, string? reference)
    {
        invoice.RecordPayment(amount, currency);
        var payment = Create(number, PaymentDirection.Incoming, amount, currency, method, paidOn, reference);
        payment.CustomerInvoiceId = invoice.Id;
        return payment;
    }

    /// <summary>Records money paid and applies it to the vendor invoice.</summary>
    public static Payment Pay(
        string number, VendorInvoice invoice, decimal amount, string currency, PaymentMethod method, DateOnly paidOn, string? reference)
    {
        invoice.RecordPayment(amount, currency);
        var payment = Create(number, PaymentDirection.Outgoing, amount, currency, method, paidOn, reference);
        payment.VendorInvoiceId = invoice.Id;
        return payment;
    }

    private static Payment Create(
        string number, PaymentDirection direction, decimal amount, string currency, PaymentMethod method, DateOnly paidOn, string? reference) =>
        new()
        {
            Number = Guard.NotEmpty(number, PaymentFields.Number),
            Direction = direction,
            Amount = Guard.Positive(amount, PaymentFields.Amount),
            Currency = Guard.NotEmpty(currency, PaymentFields.Currency).ToUpperInvariant(),
            Method = method,
            PaidOn = paidOn,
            Reference = Guard.Optional(reference, PaymentFields.Reference)
        };
}
