using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Warehousing;

public sealed record WarehouseDto(
    Guid Id, string Code, string Name, AddressDto Address, decimal CapacityCbm, decimal UsedCbm, decimal FreeCbm, decimal Utilization,
    int ItemCount, Guid? ProviderVendorId, bool IsActive);

public sealed record InventoryItemDto(
    Guid Id, Guid WarehouseId, string WarehouseCode, Guid CustomerId, string CustomerName, string Sku, string Description,
    decimal QuantityOnHand, decimal VolumePerUnitCbm, decimal VolumeOnHandCbm);

public sealed record WarehouseAvailabilityDto(WarehouseDto Warehouse, IReadOnlyList<InventoryItemDto> Items);

public sealed record InventoryMovementDto(
    Guid Id, Guid InventoryItemId, string Sku, Guid WarehouseId, InventoryMovementType Type, decimal QuantityChange,
    Guid? ShipmentId, string? ShipmentNumber, string? Reference, string? Reason, DateTime OccurredAtUtc);
