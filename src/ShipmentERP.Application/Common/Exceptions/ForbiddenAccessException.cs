using ShipmentERP.Domain.Common;

namespace ShipmentERP.Application.Common.Exceptions;

/// <summary>The user is authenticated but not allowed to perform this business action (e.g. wrong approver role).</summary>
public sealed class ForbiddenAccessException : Exception
{
    public Error Error { get; }

    public string Code => Error.Code;

    public ForbiddenAccessException(Error error) : base(error.Message)
    {
        Error = error;
    }
}
