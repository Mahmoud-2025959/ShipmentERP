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

public sealed record UpdateCustomerCommand(Guid Id, string Name, string Email, string? Phone, AddressDto BillingAddress) : IRequest;

internal sealed class UpdateCustomerValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(CustomerFields.Name.MaxLength);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.BillingAddress).NotNull().SetValidator(new AddressValidator());
    }
}

internal sealed class UpdateCustomerHandler : IRequestHandler<UpdateCustomerCommand>
{
    private readonly ICustomerRepository _customers;

    public UpdateCustomerHandler(ICustomerRepository customers) => _customers = customers;

    public async Task Handle(UpdateCustomerCommand request, CancellationToken ct)
    {
        var customer = await _customers.GetForUpdateAsync(request.Id, ct);
        customer.UpdateDetails(request.Name, request.Email, request.Phone, request.BillingAddress.ToDomain());
        await _customers.SaveChangesAsync(ct);
    }
}
