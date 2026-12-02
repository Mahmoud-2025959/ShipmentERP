using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Warehousing;

public static class WarehouseFields
{
    public static readonly TextField Code = TextField.Of<Warehouse>(nameof(Warehouse.Code), FieldLengths.Code);
    public static readonly TextField Name = TextField.Of<Warehouse>(nameof(Warehouse.Name), FieldLengths.Name);
    public static readonly Field CapacityCbm = Field.Of<Warehouse>(nameof(Warehouse.CapacityCbm));
    public static readonly Field Address = Field.Of<Warehouse>(nameof(Warehouse.Address));
}

public static class InventoryItemFields
{
    public static readonly Field WarehouseId = Field.Of<InventoryItem>(nameof(InventoryItem.WarehouseId));
    public static readonly Field CustomerId = Field.Of<InventoryItem>(nameof(InventoryItem.CustomerId));
    public static readonly TextField Sku = TextField.Of<InventoryItem>(nameof(InventoryItem.Sku), FieldLengths.Sku);
    public static readonly TextField Description = TextField.Of<InventoryItem>(nameof(InventoryItem.Description), FieldLengths.LineDescription);
    public static readonly Field VolumePerUnitCbm = Field.Of<InventoryItem>(nameof(InventoryItem.VolumePerUnitCbm));
    public static readonly Field Quantity = Field.Of<InventoryItem>(nameof(Quantity));
}

public static class InventoryMovementFields
{
    public static readonly TextField Reference = TextField.Of<InventoryMovement>(nameof(InventoryMovement.Reference), FieldLengths.Reference);
    public static readonly TextField Reason = TextField.Of<InventoryMovement>(nameof(InventoryMovement.Reason), FieldLengths.Reason);
    public static readonly Field ShipmentId = Field.Of<InventoryMovement>(nameof(InventoryMovement.ShipmentId));
}
