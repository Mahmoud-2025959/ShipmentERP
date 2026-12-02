using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Procurement;

/// <summary>A carrier's price offer for a purchase request. Part of the <see cref="PurchaseRequest"/> aggregate.</summary>
public sealed class VendorQuotation : Entity
{
    public Guid PurchaseRequestId { get; private set; }
    public Guid VendorId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = default!;
    public int TransitDays { get; private set; }
    public DateOnly ValidUntil { get; private set; }
    public string? Notes { get; private set; }
    public bool IsSelected { get; private set; }

    private VendorQuotation() { }

    internal VendorQuotation(
        Guid purchaseRequestId, Guid vendorId, decimal amount, string currency, int transitDays, DateOnly validUntil, string? notes)
    {
        if (transitDays <= default(int))
            throw new BusinessRuleException(ValidationErrors.MustBePositive(VendorQuotationFields.TransitDays.Name));

        PurchaseRequestId = purchaseRequestId;
        VendorId = Guard.NotEmpty(vendorId, VendorQuotationFields.VendorId);
        Amount = Guard.Positive(amount, VendorQuotationFields.Amount);
        Currency = Guard.NotEmpty(currency, VendorQuotationFields.Currency).ToUpperInvariant();
        TransitDays = transitDays;
        ValidUntil = validUntil;
        Notes = Guard.Optional(notes, VendorQuotationFields.Notes);
    }

    public bool IsValidOn(DateOnly date) => ValidUntil >= date;

    internal void Select() => IsSelected = true;

    internal void Unselect() => IsSelected = false;
}
