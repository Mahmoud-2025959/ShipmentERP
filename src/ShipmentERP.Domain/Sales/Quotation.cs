using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Domain.Sales;

public sealed class Quotation : AuditableEntity
{
    private readonly List<QuotationLine> _lines = new();

    public string Number { get; private set; } = default!;
    public Guid ShipmentRequestId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string Currency { get; private set; } = default!;
    public DateOnly ValidUntil { get; private set; }
    public decimal TaxRate { get; private set; }
    public QuotationStatus Status { get; private set; }
    public string? RejectionReason { get; private set; }
    public Guid? SalesOrderId { get; private set; }

    public IReadOnlyCollection<QuotationLine> Lines => _lines.AsReadOnly();

    // Persisted (not only computed) so reports can aggregate without loading lines.
    public decimal Subtotal { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal Total { get; private set; }

    private Quotation() { }

    public static Quotation CreateFor(ShipmentRequest request, string number, string currency, DateOnly validUntil, decimal taxRate)
    {
        if (request.Status == ShipmentRequestStatus.Cancelled)
            throw new BusinessRuleException("ShipmentRequest.Cancelled", "Cannot quote a cancelled request.");
        if (taxRate is < 0 or > 1)
            throw new BusinessRuleException("Validation.Quotation.TaxRate", "Tax rate must be between 0 and 1.");

        var quotation = new Quotation
        {
            Number = Guard.NotEmpty(number, "Quotation.Number", 30),
            ShipmentRequestId = request.Id,
            CustomerId = request.CustomerId,
            Currency = Guard.NotEmpty(currency, "Quotation.Currency", 3).ToUpperInvariant(),
            ValidUntil = validUntil,
            TaxRate = taxRate,
            Status = QuotationStatus.Draft
        };

        request.MarkQuoted();
        return quotation;
    }

    public QuotationLine AddLine(ChargeType chargeType, string description, decimal quantity, decimal unitPrice)
    {
        EnsureEditable();
        var line = new QuotationLine(Id, chargeType, description, quantity, unitPrice);
        _lines.Add(line);
        Recalculate();
        return line;
    }

    public void RemoveLine(Guid lineId)
    {
        EnsureEditable();
        var line = _lines.SingleOrDefault(l => l.Id == lineId)
            ?? throw new BusinessRuleException("Quotation.LineNotFound", "Quotation line not found.");
        _lines.Remove(line);
        Recalculate();
    }

    public void SubmitForApproval(DateOnly today)
    {
        EnsureEditable();
        if (_lines.Count == 0)
            throw new BusinessRuleException("Quotation.NoLines", "A quotation must have at least one line before submission.");
        if (ValidUntil < today)
            throw new BusinessRuleException("Quotation.Expired", "Quotation validity date has passed.");

        Status = QuotationStatus.PendingApproval;
        RejectionReason = null;
        Raise(new QuotationSubmittedForApproval(Id, Number, CustomerId, Total, Currency));
    }

    public void Approve()
    {
        EnsureStatus(QuotationStatus.PendingApproval, "approve");
        Status = QuotationStatus.Approved;
        Raise(new QuotationApproved(Id, Number, CustomerId));
    }

    public void Reject(string reason)
    {
        EnsureStatus(QuotationStatus.PendingApproval, "reject");
        Status = QuotationStatus.Rejected;
        RejectionReason = Guard.NotEmpty(reason, "Quotation.RejectionReason", 1000);
        Raise(new QuotationRejected(Id, Number, CustomerId, RejectionReason));
    }

    /// <summary>A rejected quotation can be reworked and submitted again.</summary>
    public void Revise()
    {
        EnsureStatus(QuotationStatus.Rejected, "revise");
        Status = QuotationStatus.Draft;
    }

    public void Cancel()
    {
        if (Status is QuotationStatus.ConvertedToOrder or QuotationStatus.Cancelled)
            throw new BusinessRuleException("Quotation.InvalidStatus", $"Cannot cancel a quotation in status {Status}.");
        Status = QuotationStatus.Cancelled;
    }

    internal void MarkConverted(Guid salesOrderId)
    {
        EnsureStatus(QuotationStatus.Approved, "convert");
        Status = QuotationStatus.ConvertedToOrder;
        SalesOrderId = salesOrderId;
    }

    private void Recalculate()
    {
        Subtotal = _lines.Sum(l => l.LineTotal);
        TaxAmount = Math.Round(Subtotal * TaxRate, 2, MidpointRounding.AwayFromZero);
        Total = Subtotal + TaxAmount;
    }

    private void EnsureEditable()
    {
        if (Status != QuotationStatus.Draft)
            throw new BusinessRuleException("Quotation.NotEditable", $"Quotation is {Status} and cannot be changed.");
    }

    private void EnsureStatus(QuotationStatus expected, string action)
    {
        if (Status != expected)
            throw new BusinessRuleException("Quotation.InvalidStatus", $"Cannot {action} a quotation in status {Status}.");
    }
}
