using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Procurement;

/// <summary>Field names and sizes of <see cref="PurchaseRequest"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class PurchaseRequestFields
{
    public static readonly TextField Number = TextField.Of<PurchaseRequest>(nameof(PurchaseRequest.Number), FieldLengths.DocumentNumber);
    public static readonly Field ShipmentId = Field.Of<PurchaseRequest>(nameof(PurchaseRequest.ShipmentId));
    public static readonly TextField Reason = TextField.Of<PurchaseRequest>(nameof(PurchaseRequest.Reason), FieldLengths.Reason);
    public static readonly TextField CancellationReason = TextField.Of<PurchaseRequest>(nameof(PurchaseRequest.CancellationReason), FieldLengths.Reason);
}

/// <summary>Field names and sizes of <see cref="VendorQuotation"/>.</summary>
public static class VendorQuotationFields
{
    public static readonly Field VendorId = Field.Of<VendorQuotation>(nameof(VendorQuotation.VendorId));
    public static readonly Field Amount = Field.Of<VendorQuotation>(nameof(VendorQuotation.Amount));
    public static readonly TextField Currency = TextField.Of<VendorQuotation>(nameof(VendorQuotation.Currency), FieldLengths.CurrencyCode);
    public static readonly Field TransitDays = Field.Of<VendorQuotation>(nameof(VendorQuotation.TransitDays));
    public static readonly TextField Notes = TextField.Of<VendorQuotation>(nameof(VendorQuotation.Notes), FieldLengths.LongText);
}

/// <summary>Field names and sizes of <see cref="PurchaseOrder"/>.</summary>
public static class PurchaseOrderFields
{
    public static readonly TextField Number = TextField.Of<PurchaseOrder>(nameof(PurchaseOrder.Number), FieldLengths.DocumentNumber);
    public static readonly TextField Currency = TextField.Of<PurchaseOrder>(nameof(PurchaseOrder.Currency), FieldLengths.CurrencyCode);
    public static readonly TextField RejectionReason = TextField.Of<PurchaseOrder>(nameof(PurchaseOrder.RejectionReason), FieldLengths.LongText);
    public static readonly TextField CancellationReason = TextField.Of<PurchaseOrder>(nameof(PurchaseOrder.CancellationReason), FieldLengths.Reason);
}
