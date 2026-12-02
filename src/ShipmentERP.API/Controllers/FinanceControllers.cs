using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Finance;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Controllers;

public sealed class PaymentsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<PagedResult<PaymentDto>> List([FromQuery] GetPaymentsQuery query, CancellationToken ct) => Sender.Send(query, ct);
}

public sealed class ExpensesController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<PagedResult<ExpenseDto>> List([FromQuery] GetExpensesQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpPost]
    [Authorize(Policy = Permissions.FinanceWrite)]
    public Task<CreatedResponse> Record(RecordExpenseCommand command, CancellationToken ct) => Sender.Send(command, ct);
}

/// <summary>Step 16 / ERP-10: profit of a shipment (revenue − carrier cost − expenses).</summary>
[Route(ApiRoutes.Shipments)]
public sealed class ShipmentProfitabilityController : ApiControllerBase
{
    [HttpGet(ApiRoutes.Profitability)]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<ShipmentProfitabilityDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetShipmentProfitabilityQuery(id), ct);
}
