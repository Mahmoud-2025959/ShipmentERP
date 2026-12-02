using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Vendors;
using ShipmentERP.Application.Common.Validation;
using ShipmentERP.Application.Common;

namespace ShipmentERP.Application.Shipments;

/// <summary>Step 4: Operations converts a confirmed sales order into a shipment.</summary>
public sealed record CreateShipmentFromSalesOrderCommand(Guid SalesOrderId, DateOnly? PlannedPickupDate, DateOnly PlannedDeliveryDate)
    : IRequest<CreatedResponse>;

internal sealed class CreateShipmentValidator : AbstractValidator<CreateShipmentFromSalesOrderCommand>
{
    public CreateShipmentValidator()
    {
        RuleFor(x => x.SalesOrderId).NotEmpty();
        RuleFor(x => x.PlannedDeliveryDate)
            .GreaterThanOrEqualTo(x => x.PlannedPickupDate ?? DateOnly.MinValue)
            .WithMessage(ShipmentErrors.InvalidDates.Message);
    }
}

internal sealed class CreateShipmentFromSalesOrderHandler : IRequestHandler<CreateShipmentFromSalesOrderCommand, CreatedResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;
    private readonly TimeProvider _timeProvider;

    public CreateShipmentFromSalesOrderHandler(IApplicationDbContext db, IDocumentNumberGenerator numbers, TimeProvider timeProvider)
    {
        _db = db;
        _numbers = numbers;
        _timeProvider = timeProvider;
    }

    public async Task<CreatedResponse> Handle(CreateShipmentFromSalesOrderCommand request, CancellationToken ct)
    {
        var order = await _db.SalesOrders.FirstOrDefaultAsync(o => o.Id == request.SalesOrderId, ct)
            ?? throw NotFoundException.For<SalesOrder>(request.SalesOrderId);

        var number = await _numbers.NextAsync(DocumentSequence.Shipment, ct);
        var shipment = Shipment.CreateFromSalesOrder(
            order, number, request.PlannedPickupDate ?? order.RequestedPickupDate, request.PlannedDeliveryDate, _timeProvider.UtcNow());

        _db.Shipments.Add(shipment);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(shipment.Id, shipment.Number);
    }
}
