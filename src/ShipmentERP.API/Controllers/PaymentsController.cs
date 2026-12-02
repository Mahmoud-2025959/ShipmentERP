using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Finance;

namespace ShipmentERP.API.Controllers;

public sealed class PaymentsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<PagedResult<PaymentDto>> List([FromQuery] GetPaymentsQuery query, CancellationToken ct) => Sender.Send(query, ct);
}
