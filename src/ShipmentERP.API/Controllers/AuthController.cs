using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Auth;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Security;

namespace ShipmentERP.API.Controllers;

public sealed class AuthController : ApiControllerBase
{
    [AllowAnonymous]
    [HttpPost(ApiRoutes.Login)]
    public Task<AuthResult> Login(LoginCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpGet(ApiRoutes.Me)]
    public IActionResult Me([FromServices] ICurrentUser user) => Ok(new
    {
        user.UserId,
        user.UserName,
        user.DepartmentId,
        user.Roles,
        Permissions = User.FindAll(Permissions.ClaimType).Select(c => c.Value)
    });

    [HttpGet(ApiRoutes.Users)]
    [Authorize(Policy = Permissions.AdminUsers)]
    public Task<IReadOnlyList<UserSummary>> Users([FromServices] IIdentityService identity, CancellationToken ct) =>
        identity.GetUsersAsync(ct);
}
