namespace ShipmentERP.Application.Shipments;

/// <summary>Owned by Operations, implemented by the Warehouse module: can a shipment leave from this warehouse?</summary>
public interface IWarehouseDirectory
{
    Task<bool> IsActiveAsync(Guid warehouseId, CancellationToken cancellationToken);
}
