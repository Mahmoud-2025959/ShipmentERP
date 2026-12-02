using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Organization;

namespace ShipmentERP.API.Controllers;

/// <summary>Driver records (internal employees and carrier drivers). The driver list is served by the organization endpoints.</summary>
[Route(ApiRoutes.DriversResource)]
public sealed partial class DriversController : ApiControllerBase
{
    [HttpPost]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task<Guid> Register(RegisterDriverCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPost(ApiRoutes.License)]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task RenewLicense(Guid id, LicenseRequest body, CancellationToken ct) =>
        Sender.Send(new RenewDriverLicenseCommand(id, body.LicenseNumber, body.LicenseExpiry), ct);
}
