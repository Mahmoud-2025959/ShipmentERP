using System.Globalization;

namespace ShipmentERP.Infrastructure.Persistence;

/// <summary>
/// Builds small SQL Server expressions for check constraints and index filters from column names
/// (taken with nameof) and domain constants, so no SQL text with hard-coded names or numbers is written by hand.
/// </summary>
internal static class Sql
{
    public const string NVarCharMax = "nvarchar(max)";
    public const string True = "1";

    public static string Column(string name) => $"[{name}]";

    public static string NextValueFor(string schema, string sequence) => $"SELECT NEXT VALUE FOR {Column(schema)}.{Column(sequence)}";

    public static string Value(IFormattable value) => value.ToString(null, CultureInfo.InvariantCulture);

    public static string EnumValue<TEnum>(TEnum value) where TEnum : struct, Enum => Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

    public static string Equal(string left, string right) => $"{left} = {right}";
    public static string NotEqual(string left, string right) => $"{left} <> {right}";
    public static string GreaterThan(string left, string right) => $"{left} > {right}";
    public static string GreaterOrEqual(string left, string right) => $"{left} >= {right}";
    public static string LessOrEqual(string left, string right) => $"{left} <= {right}";
    public static string Between(string operand, string low, string high) => $"{operand} BETWEEN {low} AND {high}";
    public static string Plus(string left, string right) => $"{left} + {right}";
    public static string IsNull(string operand) => $"{operand} IS NULL";
    public static string IsNotNull(string operand) => $"{operand} IS NOT NULL";
    public static string And(params string[] conditions) => string.Join(" AND ", conditions);
    public static string Or(params string[] conditions) => string.Join(" OR ", conditions);
    public static string In(string operand, params string[] values) => $"{operand} IN ({string.Join(", ", values)})";
    public static string Group(string condition) => $"({condition})";
}
