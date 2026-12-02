using System.Reflection;
using System.Text;

namespace ShipmentERP.Application.Reporting;

/// <summary>
/// Turns read models into report tables. Titles and column headers come from the property names
/// (<c>OnTimeRate</c> → "On time rate"), so reports never carry a second, hand-written copy of the labels.
/// </summary>
public static class ReportTables
{
    private const char Space = ' ';
    private const string MetricColumn = "Metric";
    private const string ValueColumn = "Value";

    /// <summary>A two-column table (metric, value) from the scalar properties of a KPI record.</summary>
    public static ReportTable Kpis(string title, object record)
    {
        var rows = ScalarProperties(record.GetType())
            .Select(p => (IReadOnlyList<object?>)new[] { Humanize(p.Name), p.GetValue(record) })
            .ToList();
        return new ReportTable(Humanize(title), new[] { MetricColumn, ValueColumn }, rows);
    }

    /// <summary>One row per item, one column per scalar property (identifiers are left out).</summary>
    public static ReportTable Rows<T>(string title, IEnumerable<T> items)
    {
        var properties = ScalarProperties(typeof(T)).ToArray();
        var rows = items
            .Select(item => (IReadOnlyList<object?>)properties.Select(p => p.GetValue(item)).ToArray())
            .ToList();
        return new ReportTable(Humanize(title), properties.Select(p => Humanize(p.Name)).ToArray(), rows);
    }

    public static string Humanize(string pascalCase)
    {
        var text = new StringBuilder(pascalCase.Length * 2);
        for (var i = 0; i < pascalCase.Length; i++)
        {
            var current = pascalCase[i];
            if (i > 0 && StartsWord(pascalCase[i - 1], current))
                text.Append(Space);
            text.Append(i == 0 ? current : char.ToLowerInvariant(current));
        }

        return text.ToString();
    }

    private static bool StartsWord(char previous, char current) =>
        (char.IsUpper(current) && !char.IsUpper(previous)) ||
        (char.IsDigit(current) && !char.IsDigit(previous)) ||
        (char.IsLetter(current) && char.IsDigit(previous));

    private static IEnumerable<PropertyInfo> ScalarProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => IsScalar(p.PropertyType));

    private static bool IsScalar(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        return underlying != typeof(Guid) &&
               (underlying.IsPrimitive || underlying.IsEnum || underlying == typeof(decimal) || underlying == typeof(string) ||
                underlying == typeof(DateTime) || underlying == typeof(DateOnly));
    }
}
