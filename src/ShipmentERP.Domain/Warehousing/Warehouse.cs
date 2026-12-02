using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Domain.Warehousing;

/// <summary>A storage location (own or rented from a warehouse provider). Owned by the Warehouse department.</summary>
public sealed class Warehouse : AuditableEntity
{
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public Address Address { get; private set; } = default!;
    public decimal CapacityCbm { get; private set; }
    /// <summary>Set when the warehouse is rented from a warehouse-provider vendor.</summary>
    public Guid? ProviderVendorId { get; private set; }
    public bool IsActive { get; private set; }

    private Warehouse() { }

    public static Warehouse Create(string code, string name, Address address, decimal capacityCbm, Guid? providerVendorId = null) =>
        new()
        {
            Code = NormalizeCode(Guard.NotEmpty(code, WarehouseFields.Code)),
            Name = Guard.NotEmpty(name, WarehouseFields.Name),
            Address = Guard.NotNull(address, WarehouseFields.Address),
            CapacityCbm = Guard.Positive(capacityCbm, WarehouseFields.CapacityCbm),
            ProviderVendorId = providerVendorId,
            IsActive = true
        };

    public static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    public decimal FreeCapacity(decimal usedCbm) => CapacityCbm - usedCbm;

    /// <summary>Utilisation as a share of capacity (0.75 = 75 %).</summary>
    public decimal Utilization(decimal usedCbm) => usedCbm / CapacityCbm;

    public void EnsureCanStore(decimal usedCbm, decimal additionalCbm)
    {
        if (!IsActive)
            throw new BusinessRuleException(WarehouseErrors.Inactive);
        if (usedCbm + additionalCbm > CapacityCbm)
            throw new BusinessRuleException(WarehouseErrors.CapacityExceeded(FreeCapacity(usedCbm)));
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
