namespace ShipmentERP.Application.Common.Interfaces;

public enum DocumentSequence
{
    ShipmentRequest,
    Quotation,
    SalesOrder,
    Shipment,
    PurchaseRequest,
    PurchaseOrder,
    CustomerInvoice,
    VendorInvoice,
    Payment
}

/// <summary>Generates human-readable, gap-tolerant document numbers such as QT-2026-000042.</summary>
public interface IDocumentNumberGenerator
{
    Task<string> NextAsync(DocumentSequence sequence, CancellationToken cancellationToken = default);
}
