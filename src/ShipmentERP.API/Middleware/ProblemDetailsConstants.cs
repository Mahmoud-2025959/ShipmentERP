namespace ShipmentERP.API.Middleware;

/// <summary>Titles and extension keys used in RFC 7807 responses, defined once.</summary>
internal static class ProblemDetailsConstants
{
    public static class Titles
    {
        public const string ValidationFailed = "Validation failed";
        public const string BusinessRuleViolated = "Business rule violated";
        public const string NotFound = "Not found";
        public const string AuthenticationFailed = "Authentication failed";
        public const string Forbidden = "Forbidden";
        public const string ConcurrencyConflict = "Concurrency conflict";
        public const string Unexpected = "An unexpected error occurred";
    }

    public static class Details
    {
        public const string ConcurrencyConflict = "The record was changed by someone else at the same time. Reload it and try again.";
    }

    public static class Extensions
    {
        public const string Code = "code";
        public const string TraceId = "traceId";
    }
}
