namespace ShipmentERP.Domain.Common;

/// <summary>Generic input validation errors. The field name is part of the code: <c>Validation.Customer.Email</c>.</summary>
public static class ValidationErrors
{
    private const string Area = "Validation";

    public static Error Required(string field) =>
        Error.For(Area, field, $"{field} is required.");

    public static Error TooLong(string field, int maxLength) =>
        Error.For(Area, field, $"{field} must be at most {maxLength} characters.");

    public static Error MustBePositive(string field) =>
        Error.For(Area, field, $"{field} must be greater than zero.");

    public static Error MustNotBeNegative(string field) =>
        Error.For(Area, field, $"{field} cannot be negative.");

    public static Error OutOfRange(string field, decimal min, decimal max) =>
        Error.For(Area, field, $"{field} must be between {min} and {max}.");
}
