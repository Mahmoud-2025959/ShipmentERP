namespace ShipmentERP.Infrastructure.Persistence.Seed;

/// <summary>Business keys of seeded records that later seeding steps look up again.</summary>
internal static class SeedCodes
{
    public const string StorageProvider = "V-WH-01";
    public const string OpeningStockReference = "OPENING-STOCK";

    public const string FastLaneCarrier = "V-CAR-01";
    public const string SinaiCarrier = "V-CAR-02";
    public const string DeltaCustomer = "C-1001";
    public const string RedSeaCustomer = "C-1003";
    public const string FastLaneContract = "VC-FASTLANE-01";
    public const string SinaiContract = "VC-SINAI-01";
    public const string DeltaContract = "CC-DELTA-01";
    public const string RedSeaContract = "CC-REDSEA-01";

    /// <summary>Description of the history's overhead expenses; its presence means the history is already seeded.</summary>
    public const string HistoryMarker = "Warehouse rent - Ismailia free zone";
}
