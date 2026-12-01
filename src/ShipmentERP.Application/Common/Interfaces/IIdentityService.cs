namespace ShipmentERP.Application.Common.Interfaces;

public sealed record AuthResult(
    string AccessToken,
    DateTime ExpiresAtUtc,
    Guid UserId,
    string Email,
    string FullName,
    Guid? DepartmentId,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);

public sealed record UserSummary(Guid Id, string Email, string FullName, Guid? DepartmentId, bool IsActive, IReadOnlyCollection<string> Roles);

public interface IIdentityService
{
    /// <summary>Returns null when the credentials are invalid, the user is inactive or locked out.</summary>
    Task<AuthResult?> LoginAsync(string email, string password, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserSummary>> GetUsersAsync(CancellationToken cancellationToken = default);
}
