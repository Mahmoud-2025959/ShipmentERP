using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Shipments;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Procurement;

/// <summary>Procurement's answer to Operations: is this carrier ordered (approved PO) for this shipment?</summary>
internal sealed class CarrierPurchaseVerifier : ICarrierPurchaseVerifier
{
    private readonly IApplicationDbContext _db;

    public CarrierPurchaseVerifier(IApplicationDbContext db) => _db = db;

    public Task<bool> HasApprovedOrderAsync(Guid shipmentId, Guid carrierVendorId, CancellationToken cancellationToken) =>
        _db.PurchaseOrders.AnyAsync(
            o => o.ShipmentId == shipmentId && o.VendorId == carrierVendorId && o.Status == PurchaseOrderStatus.Approved,
            cancellationToken);
}
