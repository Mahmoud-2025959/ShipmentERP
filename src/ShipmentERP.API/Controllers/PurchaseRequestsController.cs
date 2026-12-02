using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Procurement;

namespace ShipmentERP.API.Controllers;

/// <summary>Procurement: purchase requests are opened automatically when a shipment needs an external carrier (step 6).</summary>
[Route(ApiRoutes.PurchaseRequests)]
public sealed class PurchaseRequestsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.ProcurementRead)]
    public Task<PagedResult<PurchaseRequestListItemDto>> List([FromQuery] GetPurchaseRequestsQuery query, CancellationToken ct) =>
        Sender.Send(query, ct);

    [HttpGet(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.ProcurementRead)]
    public Task<PurchaseRequestDetailsDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetPurchaseRequestQuery(id), ct);

    /// <summary>Step 6: record a carrier's quotation.</summary>
    [HttpPost(ApiRoutes.Quotations)]
    [Authorize(Policy = Permissions.ProcurementWrite)]
    public Task<Guid> AddQuotation(Guid id, VendorQuotationRequest body, CancellationToken ct) =>
        Sender.Send(new AddVendorQuotationCommand(id, body.VendorId, body.Amount, body.Currency, body.TransitDays, body.ValidUntil, body.Notes), ct);

    /// <summary>Step 6 through the carrier integration: ask all approved carriers for rates (mock carrier API).</summary>
    [HttpPost(ApiRoutes.RequestQuotes)]
    [Authorize(Policy = Permissions.ProcurementWrite)]
    public Task<RequestCarrierQuotesResult> RequestQuotes(Guid id, CancellationToken ct) => Sender.Send(new RequestCarrierQuotesCommand(id), ct);

    /// <summary>Step 7: select the winning quotation; a draft purchase order is created.</summary>
    [HttpPost(ApiRoutes.SelectQuotation)]
    [Authorize(Policy = Permissions.ProcurementWrite)]
    public Task<CreatedResponse> SelectQuotation(Guid id, Guid quotationId, CancellationToken ct) =>
        Sender.Send(new SelectVendorQuotationCommand(id, quotationId), ct);

    [HttpPost(ApiRoutes.Cancel)]
    [Authorize(Policy = Permissions.ProcurementWrite)]
    public async Task<IActionResult> Cancel(Guid id, ReasonRequest body, CancellationToken ct)
    {
        await Sender.Send(new CancelPurchaseRequestCommand(id, body.Reason), ct);
        return NoContent();
    }

    public sealed record VendorQuotationRequest(Guid VendorId, decimal Amount, string Currency, int TransitDays, DateOnly ValidUntil, string? Notes);
}
