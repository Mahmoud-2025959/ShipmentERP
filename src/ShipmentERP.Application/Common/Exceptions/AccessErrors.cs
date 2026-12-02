using ShipmentERP.Domain.Common;

namespace ShipmentERP.Application.Common.Exceptions;

/// <summary>Business-level access errors (the user is known but may not perform this action).</summary>
public static class AccessErrors
{
    private const string Area = "Access";

    public static readonly Error AuthenticationRequired = Error.For(
        Area, nameof(AuthenticationRequired), "Only an authenticated user can perform this action.");

    public static readonly Error WrongApproverDepartment = Error.For(
        Area, nameof(WrongApproverDepartment), "This approval must be decided by the responsible department.");

    public static Error WrongApproverRole(string requiredRole) => Error.For(
        Area, nameof(WrongApproverRole), $"This approval requires the role '{requiredRole}'.");
}
