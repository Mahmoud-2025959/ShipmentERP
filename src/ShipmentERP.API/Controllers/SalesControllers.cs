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

public sealed class QuotationsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.SalesRead)]
    public Task<PagedResult<QuotationListItemDto>> List([FromQuery] GetQuotationsQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.SalesRead)]
    public Task<QuotationDetailsDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetQuotationQuery(id), ct);

    /// <summary>Step 2a: Sales prepares a quotation for the request.</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.SalesWrite)]
    public async Task<ActionResult<CreatedResponse>> Create(CreateQuotationCommand command, CancellationToken ct)
    {
        var result = await Sender.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPost(ApiRoutes.Lines)]
    [Authorize(Policy = Permissions.SalesWrite)]
    public Task<Guid> AddLine(Guid id, QuotationLineInput line, CancellationToken ct) => Sender.Send(new AddQuotationLineCommand(id, line), ct);

    [HttpDelete(ApiRoutes.Line)]
    [Authorize(Policy = Permissions.SalesWrite)]
    public async Task<IActionResult> RemoveLine(Guid id, Guid lineId, CancellationToken ct)
    {
        await Sender.Send(new RemoveQuotationLineCommand(id, lineId), ct);
        return NoContent();
    }

    /// <summary>Step 2b: submit for approval (approver chosen by the configured approval policy).</summary>
    [HttpPost(ApiRoutes.Submit)]
    [Authorize(Policy = Permissions.SalesWrite)]
    public Task<SubmitQuotationResult> Submit(Guid id, CancellationToken ct) => Sender.Send(new SubmitQuotationCommand(id), ct);

    [HttpPost(ApiRoutes.Revise)]
    [Authorize(Policy = Permissions.SalesWrite)]
    public async Task<IActionResult> Revise(Guid id, CancellationToken ct)
    {
        await Sender.Send(new ReviseQuotationCommand(id), ct);
        return NoContent();
    }

    /// <summary>Step 3 (manual fallback): conversion also happens automatically when the quotation is approved.</summary>
    [HttpPost(ApiRoutes.ConvertToOrder)]
    [Authorize(Policy = Permissions.SalesWrite)]
    public Task<CreatedResponse> Convert(Guid id, CancellationToken ct) => Sender.Send(new ConvertQuotationToSalesOrderCommand(id), ct);
}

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
