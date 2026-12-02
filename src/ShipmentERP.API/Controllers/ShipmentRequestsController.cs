using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Sales;

namespace ShipmentERP.API.Controllers;

[Route(ApiRoutes.ShipmentRequests)]
public sealed class ShipmentRequestsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.SalesRead)]
    public Task<PagedResult<ShipmentRequestDto>> List([FromQuery] GetShipmentRequestsQuery query, CancellationToken ct) => Sender.Send(query, ct);

    /// <summary>Step 1: Sales receives a shipment request from a customer.</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.SalesWrite)]
    public Task<CreatedResponse> Create(CreateShipmentRequestCommand command, CancellationToken ct) => Sender.Send(command, ct);
}
