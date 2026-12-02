namespace ShipmentERP.Application.Reporting;

/// <summary>Labels shown on dashboards and in exported reports, defined once.</summary>
public static class ReportingTexts
{
    public const string OwnFleet = "Own fleet";
    public const string DashboardSuffix = "dashboard";

    public static string DashboardTitle(DashboardKind kind) => $"{kind} {DashboardSuffix}";
}

/// <summary>Rounding and list sizes of the BI read models.</summary>
internal static class ReportingDefaults
{
    public const int RateDecimals = 4;
    public const int DaysDecimals = 2;
    public const int TopCount = 10;
    public const int ScoreDecimals = 2;

    public static decimal Rate(int part, int whole) =>
        whole == default ? decimal.Zero : Math.Round(part / (decimal)whole, RateDecimals);
}
