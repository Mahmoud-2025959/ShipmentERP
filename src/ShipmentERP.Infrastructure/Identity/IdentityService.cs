using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;

namespace ShipmentERP.Infrastructure.Identity;

internal sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly JwtOptions _jwt;
    private readonly TimeProvider _timeProvider;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IOptions<JwtOptions> jwtOptions,
        TimeProvider timeProvider)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _jwt = jwtOptions.Value;
        _timeProvider = timeProvider;
    }

    public async Task<AuthResult?> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null || !user.IsActive)
            return null;

        if (await _userManager.IsLockedOutAsync(user))
            return null;

        if (!await _userManager.CheckPasswordAsync(user, password))
        {
            await _userManager.AccessFailedAsync(user);
            return null;
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var roles = (await _userManager.GetRolesAsync(user)).ToArray();
        var permissions = await GetPermissionsAsync(roles);

        var claims = new List<Claim>
        {
            new(AppClaims.UserId, user.Id.ToString()),
            new(AppClaims.Name, user.Email!),
            new(AppClaims.Email, user.Email!),
            new(AppClaims.FullName, user.FullName)
        };
        if (user.DepartmentId.HasValue)
            claims.Add(new Claim(AppClaims.DepartmentId, user.DepartmentId.Value.ToString()));
        claims.AddRange(roles.Select(r => new Claim(AppClaims.Role, r)));
        claims.AddRange(permissions.Select(p => new Claim(AppClaims.Permission, p)));

        var expires = _timeProvider.GetUtcNow().UtcDateTime.AddMinutes(_jwt.ExpiryMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SigningKey)), SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);

        return new AuthResult(token, expires, user.Id, user.Email!, user.FullName, user.DepartmentId, roles, permissions);
    }

    public async Task<IReadOnlyList<UserSummary>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userManager.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync(cancellationToken);
        var result = new List<UserSummary>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(new UserSummary(user.Id, user.Email!, user.FullName, user.DepartmentId, user.IsActive, roles.ToArray()));
        }
        return result;
    }

    private async Task<string[]> GetPermissionsAsync(IEnumerable<string> roles)
    {
        var permissions = new HashSet<string>();
        foreach (var roleName in roles)
        {
            var role = await _roleManager.FindByNameAsync(roleName);
            if (role is null) continue;

            foreach (var claim in await _roleManager.GetClaimsAsync(role))
                if (claim.Type == Permissions.ClaimType)
                    permissions.Add(claim.Value);
        }
        return permissions.OrderBy(p => p).ToArray();
    }
}
