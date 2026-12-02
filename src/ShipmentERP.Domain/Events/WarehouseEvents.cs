using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Events;

public sealed record GoodsReceived(Guid InventoryItemId, Guid WarehouseId, Guid CustomerId, string Sku, decimal Quantity) : DomainEvent;

public sealed record GoodsDispatched(Guid InventoryItemId, Guid WarehouseId, Guid ShipmentId, string Sku, decimal Quantity) : DomainEvent;

public sealed record GoodsLossReported(
    Guid InventoryItemId, Guid WarehouseId, Guid CustomerId, InventoryMovementType Type, string Sku, decimal Quantity, string Reason) : DomainEvent;
