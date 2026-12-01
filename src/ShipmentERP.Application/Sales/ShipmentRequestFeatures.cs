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

namespace ShipmentERP.Application.Sales;

public sealed record CreateShipmentRequestCommand(
    Guid CustomerId, Guid? CustomerContactId, AddressDto Origin, AddressDto Destination, CargoDto Cargo,
    DateOnly RequestedPickupDate, string? Notes) : IRequest<CreatedResponse>;

public sealed record ShipmentRequestDto(
    Guid Id, string Number, Guid CustomerId, string CustomerName, AddressDto Origin, AddressDto Destination, CargoDto Cargo,
    DateOnly RequestedPickupDate, string? Notes, ShipmentRequestStatus Status, DateTime CreatedAtUtc);

public sealed record GetShipmentRequestsQuery(Guid? CustomerId, ShipmentRequestStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<ShipmentRequestDto>>;

internal sealed class CargoValidator : AbstractValidator<CargoDto>
{
    public CargoValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.WeightKg).GreaterThan(0);
        RuleFor(x => x.VolumeCbm).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Pieces).GreaterThan(0);
    }
}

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
            .WithMessage("Pickup date cannot be in the past.");
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

internal sealed class ShipmentRequestHandlers :
    IRequestHandler<CreateShipmentRequestCommand, CreatedResponse>,
    IRequestHandler<GetShipmentRequestsQuery, PagedResult<ShipmentRequestDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;

    public ShipmentRequestHandlers(IApplicationDbContext db, IDocumentNumberGenerator numbers)
    {
        _db = db;
        _numbers = numbers;
    }

    public async Task<CreatedResponse> Handle(CreateShipmentRequestCommand request, CancellationToken ct)
    {
        var customer = await _db.Customers.Include(c => c.Contacts).FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct)
            ?? throw new NotFoundException("Customer", request.CustomerId);
        customer.EnsureCanTrade();

        if (request.CustomerContactId.HasValue && customer.Contacts.All(c => c.Id != request.CustomerContactId))
            throw new BusinessRuleException("ShipmentRequest.ContactMismatch", "The contact does not belong to this customer.");

        var number = await _numbers.NextAsync(DocumentSequence.ShipmentRequest, ct);
        var shipmentRequest = ShipmentRequest.Create(
            number, customer.Id, request.CustomerContactId, request.Origin.ToDomain(), request.Destination.ToDomain(),
            request.Cargo.ToDomain(), request.RequestedPickupDate, request.Notes);

        _db.ShipmentRequests.Add(shipmentRequest);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(shipmentRequest.Id, shipmentRequest.Number);
    }

    public Task<PagedResult<ShipmentRequestDto>> Handle(GetShipmentRequestsQuery request, CancellationToken ct)
    {
        var requests = _db.ShipmentRequests.AsNoTracking();
        if (request.CustomerId.HasValue) requests = requests.Where(r => r.CustomerId == request.CustomerId);
        if (request.Status.HasValue) requests = requests.Where(r => r.Status == request.Status);

        return (from r in requests
                join c in _db.Customers on r.CustomerId equals c.Id
                orderby r.CreatedAtUtc descending
                select new ShipmentRequestDto(
                    r.Id, r.Number, r.CustomerId, c.Name,
                    new AddressDto(r.Origin.Line1, r.Origin.City, r.Origin.Country, r.Origin.PostalCode),
                    new AddressDto(r.Destination.Line1, r.Destination.City, r.Destination.Country, r.Destination.PostalCode),
                    new CargoDto(r.Cargo.Description, r.Cargo.WeightKg, r.Cargo.VolumeCbm, r.Cargo.Pieces),
                    r.RequestedPickupDate, r.Notes, r.Status, r.CreatedAtUtc))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
