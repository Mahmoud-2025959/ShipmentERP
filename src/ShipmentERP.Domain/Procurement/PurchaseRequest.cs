using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Domain.Procurement;

/// <summary>
/// Procurement's request for external transport for one shipment. Collects carrier quotations;
/// the selected quotation becomes a <see cref="PurchaseOrder"/>. Owned by Procurement.
/// </summary>
public sealed class PurchaseRequest : AuditableEntity
{
    private readonly List<VendorQuotation> _quotations = new();

    public string Number { get; private set; } = default!;
    public Guid ShipmentId { get; private set; }
    public string Reason { get; private set; } = default!;
    public PurchaseRequestStatus Status { get; private set; }
    public string? CancellationReason { get; private set; }

    public IReadOnlyCollection<VendorQuotation> Quotations => _quotations.AsReadOnly();

    public VendorQuotation? SelectedQuotation => _quotations.SingleOrDefault(q => q.IsSelected);

    private PurchaseRequest() { }

    public static PurchaseRequest Open(string number, Guid shipmentId, string reason)
    {
        var request = new PurchaseRequest
        {
            Number = Guard.NotEmpty(number, PurchaseRequestFields.Number),
            ShipmentId = Guard.NotEmpty(shipmentId, PurchaseRequestFields.ShipmentId),
            Reason = Guard.NotEmpty(reason, PurchaseRequestFields.Reason),
            Status = PurchaseRequestStatus.Open
        };
        request.Raise(new PurchaseRequestOpened(request.Id, request.Number, request.ShipmentId));
        return request;
    }

    public VendorQuotation AddQuotation(
        Guid vendorId, decimal amount, string currency, int transitDays, DateOnly validUntil, string? notes, DateOnly today)
    {
        if (Status is not (PurchaseRequestStatus.Open or PurchaseRequestStatus.Quoted))
            throw new BusinessRuleException(PurchaseRequestErrors.NotAcceptingQuotations);
        if (validUntil < today)
            throw new BusinessRuleException(PurchaseRequestErrors.QuotationValidityInPast);
        if (_quotations.Any(q => q.VendorId == vendorId))
            throw new BusinessRuleException(PurchaseRequestErrors.DuplicateVendorQuotation);

        var quotation = new VendorQuotation(Id, vendorId, amount, currency, transitDays, validUntil, notes);
        _quotations.Add(quotation);
        Status = PurchaseRequestStatus.Quoted;
        return quotation;
    }

    /// <summary>Marks a quotation as the winner. The caller turns it into a purchase order.</summary>
    public VendorQuotation SelectQuotation(Guid quotationId, DateOnly today)
    {
        EnsureStatus(PurchaseRequestStatus.Quoted);

        var quotation = _quotations.SingleOrDefault(q => q.Id == quotationId)
            ?? throw new BusinessRuleException(PurchaseRequestErrors.QuotationNotFound);
        if (!quotation.IsValidOn(today))
            throw new BusinessRuleException(PurchaseRequestErrors.QuotationExpired);

        quotation.Select();
        Status = PurchaseRequestStatus.Ordered;
        return quotation;
    }

    /// <summary>The purchase order was rejected or cancelled: another quotation may be selected.</summary>
    public void ReopenForSelection()
    {
        if (Status != PurchaseRequestStatus.Ordered) return; // idempotent: event may be delivered twice

        SelectedQuotation?.Unselect();
        Status = PurchaseRequestStatus.Quoted;
    }

    public void Cancel(string reason)
    {
        if (Status is PurchaseRequestStatus.Ordered or PurchaseRequestStatus.Cancelled)
            throw new BusinessRuleException(PurchaseRequestErrors.InvalidStatus(Status));

        CancellationReason = Guard.NotEmpty(reason, PurchaseRequestFields.CancellationReason);
        Status = PurchaseRequestStatus.Cancelled;
    }

    private void EnsureStatus(PurchaseRequestStatus expected)
    {
        if (Status != expected)
            throw new BusinessRuleException(PurchaseRequestErrors.InvalidStatus(Status));
    }
}
