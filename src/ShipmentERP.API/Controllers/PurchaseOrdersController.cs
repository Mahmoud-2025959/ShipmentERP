using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.API.Events;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Procurement;

namespace ShipmentERP.API.Controllers;

[Route(ApiRoutes.PurchaseOrders)]
public sealed class PurchaseOrdersController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.ProcurementRead)]
    public Task<PagedResult<PurchaseOrderDto>> List([FromQuery] GetPurchaseOrdersQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.ProcurementRead)]
    public Task<PurchaseOrderDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetPurchaseOrderQuery(id), ct);

    /// <summary>Step 8: send for approval (approver chosen by the configured approval policy).</summary>
    [HttpPost(ApiRoutes.Submit)]
    [Authorize(Policy = Permissions.ProcurementWrite)]
    public Task<SubmitPurchaseOrderResult> Submit(Guid id, CancellationToken ct) => Sender.Send(new SubmitPurchaseOrderCommand(id), ct);

    [HttpPost(ApiRoutes.Cancel)]
    [Authorize(Policy = Permissions.ProcurementWrite)]
    public async Task<IActionResult> Cancel(Guid id, ReasonRequest body, CancellationToken ct)
    {
        await Sender.Send(new CancelPurchaseOrderCommand(id, body.Reason), ct);
        return NoContent();
    }
}
