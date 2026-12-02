using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.API.Events;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Finance;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Controllers;

/// <summary>Finance: carrier bills matched to approved purchase orders (step 15).</summary>
[Route(ApiRoutes.VendorInvoices)]
public sealed class VendorInvoicesController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<PagedResult<VendorInvoiceDto>> List([FromQuery] GetVendorInvoicesQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<VendorInvoiceDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetVendorInvoiceQuery(id), ct);

    /// <summary>Procurement records the carrier's bill; Finance approves it (segregation of duties).</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.ProcurementWrite)]
    public Task<ReceiveVendorInvoiceResult> Receive(ReceiveVendorInvoiceCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPost(ApiRoutes.Payments)]
    [Authorize(Policy = Permissions.FinanceWrite)]
    public Task<CreatedResponse> RecordPayment(Guid id, PaymentRequest body, CancellationToken ct) =>
        Sender.Send(new RecordVendorPaymentCommand(id, body.Amount, body.Currency, body.Method, body.PaidOn, body.Reference), ct);
}
