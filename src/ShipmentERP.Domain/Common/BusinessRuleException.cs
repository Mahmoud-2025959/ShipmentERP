namespace ShipmentERP.Domain.Common;

/// <summary>
/// Thrown when an operation would break a business rule (invalid state transition, missing data, ...).
/// The API maps it to HTTP 422 with the <see cref="Code"/> in the problem details.
/// </summary>
public sealed class BusinessRuleException : Exception
{
    public Error Error { get; }

    public string Code => Error.Code;

    public BusinessRuleException(Error error) : base(error.Message)
    {
        Error = error;
    }
}
