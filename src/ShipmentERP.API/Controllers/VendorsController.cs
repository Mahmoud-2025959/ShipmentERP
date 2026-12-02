using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.API.Events;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Reporting;
using ShipmentERP.Application.Vendors;

namespace ShipmentERP.API.Controllers;

public sealed class VendorsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.VendorsRead)]
    public Task<IReadOnlyList<VendorDto>> List([FromQuery] GetVendorsQuery query, CancellationToken ct) => Sender.Send(query, ct);

    /// <summary>Vendor performance: shipments, on-time rate, delays, costs and quality (same figures as the vendor dashboard).</summary>
    [HttpGet(ApiRoutes.Performance)]
    [Authorize(Policy = Permissions.VendorsRead)]
    public Task<VendorPerformanceDto> Performance(Guid id, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct) =>
        Sender.Send(new GetVendorPerformanceQuery(id, from, to), ct);

    [HttpPost]
    [Authorize(Policy = Permissions.VendorsWrite)]
    public Task<CreatedResponse> Register(RegisterVendorCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPost(ApiRoutes.Approve)]
    [Authorize(Policy = Permissions.VendorsApprove)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        await Sender.Send(new ApproveVendorCommand(id), ct);
        return NoContent();
    }

    [HttpPost(ApiRoutes.Block)]
    [Authorize(Policy = Permissions.VendorsApprove)]
    public async Task<IActionResult> Block(Guid id, ShipmentERP.API.Events.ReasonRequest body, CancellationToken ct)
    {
        await Sender.Send(new BlockVendorCommand(id, body.Reason), ct);
        return NoContent();
    }
}
