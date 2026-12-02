namespace ShipmentERP.Infrastructure.Persistence;

/// <summary>Numeric precision/scale and default sizes used by the model conventions and configurations.</summary>
internal static class ColumnTypes
{
    public const int MoneyPrecision = 18;
    public const int MoneyScale = 2;

    public const int MeasurePrecision = 12;
    public const int MeasureScale = 3;

    public const int RatePrecision = 5;
    public const int RateScale = 4;

    public const int DefaultStringMaxLength = 256;
}
