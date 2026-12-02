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

public sealed record SetCustomerActiveCommand(Guid Id, bool IsActive) : IRequest;

internal sealed class SetCustomerActiveHandler : IRequestHandler<SetCustomerActiveCommand>
{
    private readonly ICustomerRepository _customers;

    public SetCustomerActiveHandler(ICustomerRepository customers) => _customers = customers;

    public async Task Handle(SetCustomerActiveCommand request, CancellationToken ct)
    {
        var customer = await _customers.GetForUpdateAsync(request.Id, ct);
        if (request.IsActive) customer.Activate(); else customer.Deactivate();
        await _customers.SaveChangesAsync(ct);
    }
}
