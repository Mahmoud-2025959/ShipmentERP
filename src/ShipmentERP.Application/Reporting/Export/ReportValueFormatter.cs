using System.Globalization;

namespace ShipmentERP.Application.Reporting;

/// <summary>Text form of report values for text-only formats (PDF). Invariant culture, so reports read the same everywhere.</summary>
public static class ReportValueFormatter
{
    private const string NumberFormat = "#,##0.####";
    private const string DateFormat = "yyyy-MM-dd";
    private const string DateTimeFormat = "yyyy-MM-dd HH:mm";

    public static string Format(object? value) => value switch
    {
        null => string.Empty,
        decimal number => number.ToString(NumberFormat, CultureInfo.InvariantCulture),
        double number => number.ToString(NumberFormat, CultureInfo.InvariantCulture),
        DateTime timestamp => timestamp.ToString(DateTimeFormat, CultureInfo.InvariantCulture),
        DateOnly date => date.ToString(DateFormat, CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };
}
