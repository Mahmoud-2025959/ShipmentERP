using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ShipmentERP.API.Controllers;

/// <summary>
/// Controllers are thin: they map HTTP to commands/queries. Workflows and rules live in the
/// Application and Domain layers, never in controllers.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    private ISender? _sender;

    protected ISender Sender => _sender ??= HttpContext.RequestServices.GetRequiredService<ISender>();
}
