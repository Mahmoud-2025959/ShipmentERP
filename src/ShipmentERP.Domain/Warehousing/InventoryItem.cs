using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Domain.Warehousing;

/// <summary>
/// Goods of one customer and SKU stored in one warehouse. The quantity on hand only changes through
/// movements, so stock is always explained by its history and can never go negative.
/// </summary>
public sealed class InventoryItem : AuditableEntity
{
    private static readonly InventoryMovementType[] LossTypes = { InventoryMovementType.Damaged, InventoryMovementType.Missing };

    private readonly List<InventoryMovement> _movements = new();

    public Guid WarehouseId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string Sku { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public decimal QuantityOnHand { get; private set; }
    public decimal VolumePerUnitCbm { get; private set; }

    public IReadOnlyCollection<InventoryMovement> Movements => _movements.AsReadOnly();

    public decimal VolumeOnHandCbm => QuantityOnHand * VolumePerUnitCbm;

    private InventoryItem() { }

    public static InventoryItem Register(Guid warehouseId, Guid customerId, string sku, string description, decimal volumePerUnitCbm) =>
        new()
        {
            WarehouseId = Guard.NotEmpty(warehouseId, InventoryItemFields.WarehouseId),
            CustomerId = Guard.NotEmpty(customerId, InventoryItemFields.CustomerId),
            Sku = NormalizeSku(Guard.NotEmpty(sku, InventoryItemFields.Sku)),
            Description = Guard.NotEmpty(description, InventoryItemFields.Description),
            VolumePerUnitCbm = Guard.NotNegative(volumePerUnitCbm, InventoryItemFields.VolumePerUnitCbm)
        };

    public InventoryMovement Receive(decimal quantity, string? reference, DateTime nowUtc)
    {
        Guard.Positive(quantity, InventoryItemFields.Quantity);
        var movement = AddMovement(InventoryMovementType.Receipt, quantity, null, reference, null, nowUtc);
        Raise(new GoodsReceived(Id, WarehouseId, CustomerId, Sku, quantity));
        return movement;
    }

    public static string NormalizeSku(string sku) => sku.Trim().ToUpperInvariant();

    /// <summary>
    /// Step 10: goods leave the warehouse for a shipment. Only the shipment customer's own goods, stored in the
    /// warehouse the shipment leaves from, can be dispatched for it.
    /// </summary>
    public InventoryMovement DispatchFor(Shipment shipment, decimal quantity, DateTime nowUtc)
    {
        Guard.NotNull(shipment, InventoryMovementFields.ShipmentId);
        if (shipment.CustomerId != CustomerId)
            throw new BusinessRuleException(InventoryErrors.CustomerMismatch);
        if (shipment.OriginWarehouseId != WarehouseId)
            throw new BusinessRuleException(InventoryErrors.WarehouseMismatch);
        EnsureInStock(quantity);

        var movement = AddMovement(InventoryMovementType.Dispatch, -quantity, shipment.Id, shipment.Number, null, nowUtc);
        Raise(new GoodsDispatched(Id, WarehouseId, shipment.Id, Sku, quantity));
        return movement;
    }

    /// <summary>Damaged or missing goods are written off with a reason.</summary>
    public InventoryMovement ReportLoss(InventoryMovementType type, decimal quantity, string reason, DateTime nowUtc)
    {
        if (!LossTypes.Contains(type))
            throw new BusinessRuleException(InventoryErrors.NotALoss(type));
        EnsureInStock(quantity);

        var text = Guard.NotEmpty(reason, InventoryMovementFields.Reason);
        var movement = AddMovement(type, -quantity, null, null, text, nowUtc);
        Raise(new GoodsLossReported(Id, WarehouseId, CustomerId, type, Sku, quantity, text));
        return movement;
    }

    private void EnsureInStock(decimal quantity)
    {
        Guard.Positive(quantity, InventoryItemFields.Quantity);
        if (quantity > QuantityOnHand)
            throw new BusinessRuleException(InventoryErrors.InsufficientStock(Sku, QuantityOnHand));
    }

    private InventoryMovement AddMovement(
        InventoryMovementType type, decimal change, Guid? shipmentId, string? reference, string? reason, DateTime nowUtc)
    {
        var movement = new InventoryMovement(Id, type, change, shipmentId, reference, reason, nowUtc);
        _movements.Add(movement);
        QuantityOnHand += change;
        return movement;
    }
}
