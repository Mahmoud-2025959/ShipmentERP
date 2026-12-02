using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Warehousing;

namespace ShipmentERP.API.Controllers;

[Route(ApiRoutes.InventoryMovements)]
public sealed class InventoryMovementsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.WarehouseRead)]
    public Task<PagedResult<InventoryMovementDto>> List([FromQuery] GetInventoryMovementsQuery query, CancellationToken ct) =>
        Sender.Send(query, ct);
}
