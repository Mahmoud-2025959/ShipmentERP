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

public sealed record UpdateShipmentStatusCommand(Guid ShipmentId, ShipmentStatus Status, string? Location, string? Note) : IRequest;

internal sealed class UpdateShipmentStatusValidator : AbstractValidator<UpdateShipmentStatusCommand>
{
    public UpdateShipmentStatusValidator()
    {
        RuleFor(x => x.Status)
            .Must(s => s is ShipmentStatus.InTransit or ShipmentStatus.OutForDelivery)
            .WithMessage(ValidationMessages.UseDedicatedStatusEndpoint);
    }
}

internal sealed class UpdateShipmentStatusHandler : IRequestHandler<UpdateShipmentStatusCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly TimeProvider _timeProvider;

    public UpdateShipmentStatusHandler(IShipmentRepository shipments, TimeProvider timeProvider)
    {
        _shipments = shipments;
        _timeProvider = timeProvider;
    }

    public async Task Handle(UpdateShipmentStatusCommand request, CancellationToken ct)
    {
        var shipment = await _shipments.GetForUpdateAsync(request.ShipmentId, ct);
        var nowUtc = _timeProvider.UtcNow();

        switch (request.Status)
        {
            case ShipmentStatus.InTransit:
                shipment.MarkInTransit(request.Location, request.Note, nowUtc);
                break;
            case ShipmentStatus.OutForDelivery:
                shipment.MarkOutForDelivery(request.Location, nowUtc);
                break;
            default:
                throw new BusinessRuleException(ShipmentErrors.UnsupportedStatus(request.Status));
        }

        await _shipments.SaveChangesAsync(ct);
    }
}
