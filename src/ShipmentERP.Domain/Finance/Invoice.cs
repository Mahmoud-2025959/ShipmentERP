using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Finance;

/// <summary>
/// What every invoice has in common: a document number, an amount due and the payments applied to it.
/// Customer and vendor invoices add their own life cycle on top (inheritance used for shared behaviour only).
/// </summary>
public abstract class Invoice : AuditableEntity
{
    public string Number { get; protected set; } = default!;
    public string Currency { get; protected set; } = default!;
    public decimal Total { get; protected set; }
    public decimal AmountPaid { get; protected set; }
    public DateOnly InvoiceDate { get; protected set; }
    public DateOnly DueDate { get; protected set; }

    public decimal Outstanding => Total - AmountPaid;

    public bool IsFullyPaid => Outstanding == decimal.Zero;

    public bool IsOverdue(DateOnly today) => Outstanding > decimal.Zero && DueDate < today;

    protected void SetDocument(string number, string currency, decimal total, DateOnly invoiceDate, DateOnly dueDate)
    {
        if (dueDate < invoiceDate)
            throw new BusinessRuleException(InvoiceErrors.DueBeforeIssue);

        Number = Guard.NotEmpty(number, InvoiceFields.Number);
        Currency = Guard.NotEmpty(currency, InvoiceFields.Currency).ToUpperInvariant();
        Total = Guard.Positive(total, InvoiceFields.Total);
        InvoiceDate = invoiceDate;
        DueDate = dueDate;
    }

    /// <summary>Adds a payment to the amount paid; never more than what is outstanding.</summary>
    protected void ApplyPayment(decimal amount, string currency)
    {
        Guard.Positive(amount, InvoiceFields.PaymentAmount);
        if (!string.Equals(currency, Currency, StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException(InvoiceErrors.CurrencyMismatch(Currency, currency));
        if (amount > Outstanding)
            throw new BusinessRuleException(InvoiceErrors.Overpayment(Outstanding, Currency));

        AmountPaid += amount;
    }
}
