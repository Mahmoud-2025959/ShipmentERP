namespace ShipmentERP.Domain.Common;

internal static class Guard
{
    public static string NotEmpty(string? value, string field, int maxLength = 200)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new BusinessRuleException($"Validation.{field}", $"{field} is required.");

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new BusinessRuleException($"Validation.{field}", $"{field} must be at most {maxLength} characters.");

        return trimmed;
    }

    public static string? Optional(string? value, string field, int maxLength = 200)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return NotEmpty(value, field, maxLength);
    }

    public static decimal Positive(decimal value, string field)
    {
        if (value <= 0)
            throw new BusinessRuleException($"Validation.{field}", $"{field} must be greater than zero.");
        return value;
    }

    public static decimal NotNegative(decimal value, string field)
    {
        if (value < 0)
            throw new BusinessRuleException($"Validation.{field}", $"{field} cannot be negative.");
        return value;
    }

    public static Guid NotEmpty(Guid value, string field)
    {
        if (value == Guid.Empty)
            throw new BusinessRuleException($"Validation.{field}", $"{field} is required.");
        return value;
    }
}
