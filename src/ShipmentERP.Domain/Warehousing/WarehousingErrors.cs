using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Warehousing;

public static class WarehouseErrors
{
    public static readonly Error Inactive = Error.For<Warehouse>(nameof(Inactive), "The warehouse is not active.");

    public static readonly Error Unavailable = Error.For<Warehouse>(nameof(Unavailable), "The warehouse does not exist or is not active.");

    public static Error DuplicateCode(string code) => Error.For<Warehouse>(nameof(DuplicateCode), $"Warehouse code {code} already exists.");

    public static Error CapacityExceeded(decimal freeCbm) => Error.For<Warehouse>(
        nameof(CapacityExceeded), $"Not enough space: only {freeCbm} m³ free.");
}

public static class InventoryErrors
{
    public static Error InsufficientStock(string sku, decimal onHand) => Error.For<InventoryItem>(
        nameof(InsufficientStock), $"Only {onHand} units of {sku} are in stock.");

    public static readonly Error CustomerMismatch = Error.For<InventoryItem>(
        nameof(CustomerMismatch), "Only the shipment customer's own goods can be dispatched for it.");

    public static readonly Error WarehouseMismatch = Error.For<InventoryItem>(
        nameof(WarehouseMismatch), "The goods are stored in a different warehouse than the one the shipment leaves from.");

    public static Error NotALoss(InventoryMovementType type) => Error.For<InventoryItem>(
        nameof(NotALoss), $"{type} is not a damage or loss movement.");
}
