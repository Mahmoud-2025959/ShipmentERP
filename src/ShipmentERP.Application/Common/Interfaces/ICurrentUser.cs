namespace ShipmentERP.Application.Common.Interfaces;

public interface ICurrentUser
{
    Guid? UserId { get; }
    string? UserName { get; }
    Guid? DepartmentId { get; }
    bool IsAuthenticated { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsInRole(string role);
    bool HasPermission(string permission);
}
