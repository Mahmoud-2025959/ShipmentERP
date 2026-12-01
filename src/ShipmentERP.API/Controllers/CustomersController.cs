using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Customers;

namespace ShipmentERP.API.Controllers;

public sealed class CustomersController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.CustomersRead)]
    public Task<PagedResult<CustomerListItemDto>> List([FromQuery] GetCustomersQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.CustomersRead)]
    public Task<CustomerDetailsDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetCustomerQuery(id), ct);

    [HttpPost]
    [Authorize(Policy = Permissions.CustomersWrite)]
    public async Task<ActionResult<CreatedResponse>> Create(CreateCustomerCommand command, CancellationToken ct)
    {
        var result = await Sender.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.CustomersWrite)]
    public async Task<IActionResult> Update(Guid id, UpdateCustomerRequest body, CancellationToken ct)
    {
        await Sender.Send(new UpdateCustomerCommand(id, body.Name, body.Email, body.Phone, body.BillingAddress), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/contacts")]
    [Authorize(Policy = Permissions.CustomersWrite)]
    public Task<CreatedResponse> AddContact(Guid id, ContactInput contact, CancellationToken ct) =>
        Sender.Send(new AddCustomerContactCommand(id, contact), ct);

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = Permissions.CustomersWrite)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        await Sender.Send(new SetCustomerActiveCommand(id, true), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [Authorize(Policy = Permissions.CustomersWrite)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await Sender.Send(new SetCustomerActiveCommand(id, false), ct);
        return NoContent();
    }

    public sealed record UpdateCustomerRequest(string Name, string Email, string? Phone, AddressDto BillingAddress);
}
