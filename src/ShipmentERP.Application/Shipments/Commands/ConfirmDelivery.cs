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

public sealed record ConfirmDeliveryCommand(Guid ShipmentId, string ReceivedByName, string? ProofOfDeliveryReference, string? Location) : IRequest;

internal sealed class ConfirmDeliveryValidator : AbstractValidator<ConfirmDeliveryCommand>
{
    public ConfirmDeliveryValidator() => RuleFor(x => x.ReceivedByName).NotEmpty().MaximumLength(ShipmentFields.ReceivedByName.MaxLength);
}

internal sealed class ConfirmDeliveryHandler : IRequestHandler<ConfirmDeliveryCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly IDriverAvailability _drivers;
    private readonly TimeProvider _timeProvider;

    public ConfirmDeliveryHandler(IShipmentRepository shipments, IDriverAvailability drivers, TimeProvider timeProvider)
    {
        _shipments = shipments;
        _drivers = drivers;
        _timeProvider = timeProvider;
    }

    public async Task Handle(ConfirmDeliveryCommand request, CancellationToken ct)
    {
        var shipment = await _shipments.GetForUpdateAsync(request.ShipmentId, ct);
        var driverId = shipment.ActiveAssignment?.DriverId;

        shipment.ConfirmDelivery(request.ReceivedByName, request.ProofOfDeliveryReference, request.Location, _timeProvider.UtcNow());
        await _drivers.ReleaseAsync(driverId, ct);

        await _shipments.SaveChangesAsync(ct);
    }
}
