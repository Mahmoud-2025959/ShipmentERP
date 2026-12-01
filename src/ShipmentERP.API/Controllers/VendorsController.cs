using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Vendors;

namespace ShipmentERP.API.Controllers;

public sealed class VendorsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.VendorsRead)]
    public Task<IReadOnlyList<VendorDto>> List([FromQuery] GetVendorsQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpPost]
    [Authorize(Policy = Permissions.VendorsWrite)]
    public Task<CreatedResponse> Register(RegisterVendorCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = Permissions.VendorsApprove)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        await Sender.Send(new ApproveVendorCommand(id), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/block")]
    [Authorize(Policy = Permissions.VendorsApprove)]
    public async Task<IActionResult> Block(Guid id, ReasonRequest body, CancellationToken ct)
    {
        await Sender.Send(new BlockVendorCommand(id, body.Reason), ct);
        return NoContent();
    }
}

public sealed record ReasonRequest(string Reason);
