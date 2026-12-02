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

public sealed record CancelShipmentCommand(Guid ShipmentId, string Reason) : IRequest;

internal sealed class CancelShipmentValidator : AbstractValidator<CancelShipmentCommand>
{
    public CancelShipmentValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(ShipmentFields.CancellationReason.MaxLength);
}

internal sealed class CancelShipmentHandler : IRequestHandler<CancelShipmentCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly IDriverAvailability _drivers;
    private readonly TimeProvider _timeProvider;

    public CancelShipmentHandler(IShipmentRepository shipments, IDriverAvailability drivers, TimeProvider timeProvider)
    {
        _shipments = shipments;
        _drivers = drivers;
        _timeProvider = timeProvider;
    }

    public async Task Handle(CancelShipmentCommand request, CancellationToken ct)
    {
        var shipment = await _shipments.GetForUpdateAsync(request.ShipmentId, ct);
        var driverId = shipment.ActiveAssignment?.DriverId;

        shipment.Cancel(request.Reason, _timeProvider.UtcNow());
        await _drivers.ReleaseAsync(driverId, ct);

        await _shipments.SaveChangesAsync(ct);
    }
}
