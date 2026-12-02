namespace ShipmentERP.Domain.Common;

/// <summary>
/// A business error: a stable machine-readable <see cref="Code"/> (returned to API clients) and a human message.
/// Codes are built from type and member names, never typed by hand, so renaming stays compiler-checked.
/// </summary>
public sealed record Error(string Code, string Message)
{
    private const char CodeSeparator = '.';

    /// <summary>Creates an error whose code is "<c>TArea.name</c>", e.g. <c>Shipment.NotAssigned</c>.</summary>
    public static Error For<TArea>(string name, string message) => new($"{typeof(TArea).Name}{CodeSeparator}{name}", message);

    /// <summary>Creates an error for an area that has no CLR type (e.g. generic validation).</summary>
    public static Error For(string area, string name, string message) => new($"{area}{CodeSeparator}{name}", message);
}
