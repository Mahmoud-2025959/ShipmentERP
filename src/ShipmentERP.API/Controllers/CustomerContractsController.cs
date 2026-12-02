using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.API.Events;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Customers;

namespace ShipmentERP.API.Controllers;

[Route(ApiRoutes.CustomerContracts)]
public sealed class CustomerContractsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.CustomersRead)]
    public Task<IReadOnlyList<CustomerContractDto>> List([FromQuery] GetCustomerContractsQuery query, CancellationToken ct) =>
        Sender.Send(query, ct);

    [HttpPost]
    [Authorize(Policy = Permissions.CustomersWrite)]
    public Task<Guid> Sign(SignCustomerContractCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPost(ApiRoutes.Terminate)]
    [Authorize(Policy = Permissions.CustomersWrite)]
    public Task Terminate(Guid id, ReasonRequest body, CancellationToken ct) =>
        Sender.Send(new TerminateCustomerContractCommand(id, body.Reason), ct);
}
