using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Application.Customers;

public sealed record AddCustomerContactCommand(Guid CustomerId, ContactInput Contact) : IRequest<CreatedResponse>;

internal sealed class AddCustomerContactHandler : IRequestHandler<AddCustomerContactCommand, CreatedResponse>
{
    private readonly ICustomerRepository _customers;

    public AddCustomerContactHandler(ICustomerRepository customers) => _customers = customers;

    public async Task<CreatedResponse> Handle(AddCustomerContactCommand request, CancellationToken ct)
    {
        var customer = await _customers.GetForUpdateAsync(request.CustomerId, ct);
        var c = request.Contact;
        var contact = customer.AddContact(c.FullName, c.Email, c.Phone, c.JobTitle, c.IsPrimary);
        await _customers.SaveChangesAsync(ct);
        return new CreatedResponse(contact.Id);
    }
}
