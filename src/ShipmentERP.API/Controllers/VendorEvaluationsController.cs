using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Procurement;

namespace ShipmentERP.API.Controllers;

/// <summary>Vendor evaluation: Procurement scores carriers; the scores feed the vendor dashboard.</summary>
[Route(ApiRoutes.VendorEvaluations)]
public sealed class VendorEvaluationsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.VendorsRead)]
    public Task<PagedResult<VendorEvaluationDto>> List(
        [FromQuery] GetVendorEvaluationsQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpPost]
    [Authorize(Policy = Permissions.ProcurementWrite)]
    public Task<Guid> Evaluate(EvaluateVendorCommand command, CancellationToken ct) => Sender.Send(command, ct);
}
