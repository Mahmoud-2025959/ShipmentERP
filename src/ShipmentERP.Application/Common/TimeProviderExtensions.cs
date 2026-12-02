namespace ShipmentERP.Application.Common;

public static class TimeProviderExtensions
{
    /// <summary>Current UTC time as <see cref="DateTime"/> (the type used by the domain model).</summary>
    public static DateTime UtcNow(this TimeProvider timeProvider) => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Current UTC date.</summary>
    public static DateOnly UtcToday(this TimeProvider timeProvider) => DateOnly.FromDateTime(timeProvider.UtcNow());
}
