namespace ShipmentERP.Infrastructure.Configuration;

/// <summary>Start-up error messages for missing or invalid configuration.</summary>
public static class ConfigurationErrors
{
    private const char KeySeparator = ':';

    public static string MissingSection(string section) =>
        $"Configuration section '{section}' is missing.";

    public static string MissingValue(string section, string key) =>
        $"Configuration value '{section}{KeySeparator}{key}' is required.";

    public static string TooShort(string section, string key, int minLength) =>
        $"Configuration value '{section}{KeySeparator}{key}' must be at least {minLength} characters.";

    public static string MissingConnectionString(string name) =>
        $"Connection string '{name}' is not configured.";
}
