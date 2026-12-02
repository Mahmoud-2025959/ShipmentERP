using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.API.Events;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Sales;

namespace ShipmentERP.API.Controllers;

[Route(ApiRoutes.SalesOrders)]
public sealed class SalesOrdersController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.SalesRead)]
    public Task<PagedResult<SalesOrderDto>> List([FromQuery] GetSalesOrdersQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.SalesRead)]
    public Task<SalesOrderDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetSalesOrderQuery(id), ct);

    [HttpPost(ApiRoutes.Cancel)]
    [Authorize(Policy = Permissions.SalesWrite)]
    public async Task<IActionResult> Cancel(Guid id, ReasonRequest body, CancellationToken ct)
    {
        await Sender.Send(new CancelSalesOrderCommand(id, body.Reason), ct);
        return NoContent();
    }
}
