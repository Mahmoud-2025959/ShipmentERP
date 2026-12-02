using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Customers;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.ValueObjects;
using ShipmentERP.Application.Common.Validation;

namespace ShipmentERP.Application.Sales;

public sealed record CreateShipmentRequestCommand(
    Guid CustomerId, Guid? CustomerContactId, AddressDto Origin, AddressDto Destination, CargoDto Cargo,
    DateOnly RequestedPickupDate, string? Notes) : IRequest<CreatedResponse>;

internal sealed class CreateShipmentRequestValidator : AbstractValidator<CreateShipmentRequestCommand>
{
    public CreateShipmentRequestValidator(TimeProvider timeProvider)
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Origin).NotNull().SetValidator(new AddressValidator());
        RuleFor(x => x.Destination).NotNull().SetValidator(new AddressValidator());
        RuleFor(x => x.Cargo).NotNull().SetValidator(new CargoValidator());
        RuleFor(x => x.RequestedPickupDate)
            .GreaterThanOrEqualTo(_ => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))
            .WithMessage(ValidationMessages.PickupDateInPast);
        RuleFor(x => x.Notes).MaximumLength(ShipmentRequestFields.Notes.MaxLength);
    }
}

internal sealed class CreateShipmentRequestHandler : IRequestHandler<CreateShipmentRequestCommand, CreatedResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;

    public CreateShipmentRequestHandler(IApplicationDbContext db, IDocumentNumberGenerator numbers)
    {
        _db = db;
        _numbers = numbers;
    }

    public async Task<CreatedResponse> Handle(CreateShipmentRequestCommand request, CancellationToken ct)
    {
        var customer = await _db.Customers.Include(c => c.Contacts).FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct)
            ?? throw NotFoundException.For<Customer>(request.CustomerId);
        customer.EnsureCanTrade();

        if (request.CustomerContactId.HasValue && customer.Contacts.All(c => c.Id != request.CustomerContactId))
            throw new BusinessRuleException(ShipmentRequestErrors.ContactMismatch);

        var number = await _numbers.NextAsync(DocumentSequence.ShipmentRequest, ct);
        var shipmentRequest = ShipmentRequest.Create(
            number, customer.Id, request.CustomerContactId, request.Origin.ToDomain(), request.Destination.ToDomain(),
            request.Cargo.ToDomain(), request.RequestedPickupDate, request.Notes);

        _db.ShipmentRequests.Add(shipmentRequest);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(shipmentRequest.Id, shipmentRequest.Number);
    }
}
