using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Finance;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Controllers;

/// <summary>Finance: customer invoices are issued automatically when a shipment is delivered (step 14).</summary>
[Route(ApiRoutes.CustomerInvoices)]
public sealed class CustomerInvoicesController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<PagedResult<CustomerInvoiceDto>> List([FromQuery] GetCustomerInvoicesQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<CustomerInvoiceDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetCustomerInvoiceQuery(id), ct);

    [HttpPost(ApiRoutes.Payments)]
    [Authorize(Policy = Permissions.FinanceWrite)]
    public Task<CreatedResponse> RecordPayment(Guid id, PaymentRequest body, CancellationToken ct) =>
        Sender.Send(new RecordCustomerPaymentCommand(id, body.Amount, body.Currency, body.Method, body.PaidOn, body.Reference), ct);

    [HttpPost(ApiRoutes.Cancel)]
    [Authorize(Policy = Permissions.FinanceWrite)]
    public async Task<IActionResult> Cancel(Guid id, ReasonRequest body, CancellationToken ct)
    {
        await Sender.Send(new CancelCustomerInvoiceCommand(id, body.Reason), ct);
        return NoContent();
    }
}

public sealed record PaymentRequest(decimal Amount, string Currency, PaymentMethod Method, DateOnly PaidOn, string? Reference);
