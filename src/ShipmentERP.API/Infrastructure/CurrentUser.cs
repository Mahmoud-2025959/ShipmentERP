using System.Security.Claims;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Infrastructure.Identity;

namespace ShipmentERP.API.Infrastructure;

internal sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public Guid? UserId => Guid.TryParse(Principal?.FindFirstValue(AppClaims.UserId), out var id) ? id : null;

    public string? UserName => Principal?.FindFirstValue(AppClaims.Name);

    public Guid? DepartmentId => Guid.TryParse(Principal?.FindFirstValue(AppClaims.DepartmentId), out var id) ? id : null;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public IReadOnlyCollection<string> Roles =>
        Principal?.FindAll(AppClaims.Role).Select(c => c.Value).ToArray() ?? Array.Empty<string>();

    public bool IsInRole(string role) => Principal?.HasClaim(AppClaims.Role, role) ?? false;

    public bool HasPermission(string permission) => Principal?.HasClaim(Permissions.ClaimType, permission) ?? false;
}
