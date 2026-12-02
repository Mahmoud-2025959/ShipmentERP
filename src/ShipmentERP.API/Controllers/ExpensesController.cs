using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Finance;

namespace ShipmentERP.API.Controllers;

public sealed class ExpensesController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<PagedResult<ExpenseDto>> List([FromQuery] GetExpensesQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpPost]
    [Authorize(Policy = Permissions.FinanceWrite)]
    public Task<CreatedResponse> Record(RecordExpenseCommand command, CancellationToken ct) => Sender.Send(command, ct);
}
