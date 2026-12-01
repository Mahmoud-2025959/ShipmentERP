namespace ShipmentERP.Application.Common.Exceptions;

/// <summary>The user is authenticated but not allowed to perform this business action (e.g. wrong approver role).</summary>
public sealed class ForbiddenAccessException : Exception
{
    public ForbiddenAccessException(string message) : base(message)
    {
    }
}
