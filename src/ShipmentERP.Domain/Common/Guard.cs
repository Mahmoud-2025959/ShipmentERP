namespace ShipmentERP.Domain.Common;

/// <summary>Argument checks for domain factories and methods. Every check names its <see cref="Field"/>.</summary>
internal static class Guard
{
    public static string NotEmpty(string? value, TextField field)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new BusinessRuleException(ValidationErrors.Required(field.Name));

        var trimmed = value.Trim();
        if (trimmed.Length > field.MaxLength)
            throw new BusinessRuleException(ValidationErrors.TooLong(field.Name, field.MaxLength));

        return trimmed;
    }

    public static string? Optional(string? value, TextField field) =>
        string.IsNullOrWhiteSpace(value) ? null : NotEmpty(value, field);

    public static decimal Positive(decimal value, Field field)
    {
        if (value <= 0)
            throw new BusinessRuleException(ValidationErrors.MustBePositive(field.Name));
        return value;
    }

    public static decimal NotNegative(decimal value, Field field)
    {
        if (value < 0)
            throw new BusinessRuleException(ValidationErrors.MustNotBeNegative(field.Name));
        return value;
    }

    public static int InRange(int value, int min, int max, Field field)
    {
        if (value < min || value > max)
            throw new BusinessRuleException(ValidationErrors.OutOfRange(field.Name, min, max));
        return value;
    }

    public static Guid NotEmpty(Guid value, Field field)
    {
        if (value == Guid.Empty)
            throw new BusinessRuleException(ValidationErrors.Required(field.Name));
        return value;
    }

    public static T NotNull<T>(T? value, Field field) where T : class =>
        value ?? throw new BusinessRuleException(ValidationErrors.Required(field.Name));
}
