namespace ShipmentERP.Application.Shipments;

/// <summary>
/// Owned by Operations, implemented by Procurement (dependency inversion): Operations only needs to know
/// whether a carrier has an approved purchase order for a shipment, not how Procurement works.
/// </summary>
public interface ICarrierPurchaseVerifier
{
    Task<bool> HasApprovedOrderAsync(Guid shipmentId, Guid carrierVendorId, CancellationToken cancellationToken);
}
