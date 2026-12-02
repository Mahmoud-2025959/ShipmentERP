using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Finance;

/// <summary>Field names and sizes shared by all invoices (see <see cref="Invoice"/>).</summary>
public static class InvoiceFields
{
    public static readonly TextField Number = TextField.Of<Invoice>(nameof(Invoice.Number), FieldLengths.DocumentNumber);
    public static readonly TextField Currency = TextField.Of<Invoice>(nameof(Invoice.Currency), FieldLengths.CurrencyCode);
    public static readonly Field Total = Field.Of<Invoice>(nameof(Invoice.Total));
    public static readonly Field PaymentAmount = Field.Of<Invoice>(nameof(PaymentAmount));
}

public static class CustomerInvoiceFields
{
    public static readonly TextField CancellationReason =
        TextField.Of<CustomerInvoice>(nameof(CustomerInvoice.CancellationReason), FieldLengths.Reason);
}

public static class VendorInvoiceFields
{
    public static readonly TextField VendorReference =
        TextField.Of<VendorInvoice>(nameof(VendorInvoice.VendorReference), FieldLengths.DocumentNumber);
    public static readonly TextField RejectionReason =
        TextField.Of<VendorInvoice>(nameof(VendorInvoice.RejectionReason), FieldLengths.LongText);
}

public static class PaymentFields
{
    public static readonly TextField Number = TextField.Of<Payment>(nameof(Payment.Number), FieldLengths.DocumentNumber);
    public static readonly Field Amount = Field.Of<Payment>(nameof(Payment.Amount));
    public static readonly TextField Currency = TextField.Of<Payment>(nameof(Payment.Currency), FieldLengths.CurrencyCode);
    public static readonly TextField Reference = TextField.Of<Payment>(nameof(Payment.Reference), FieldLengths.Reference);
}

public static class ExpenseFields
{
    public static readonly TextField Description = TextField.Of<Expense>(nameof(Expense.Description), FieldLengths.LineDescription);
    public static readonly Field Amount = Field.Of<Expense>(nameof(Expense.Amount));
    public static readonly TextField Currency = TextField.Of<Expense>(nameof(Expense.Currency), FieldLengths.CurrencyCode);
}
