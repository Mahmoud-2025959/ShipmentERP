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

/// <summary>No own capacity: hand over to Procurement to source an external carrier.</summary>
public sealed record RequireExternalCarrierCommand(Guid ShipmentId, string Reason) : IRequest;

internal sealed class RequireExternalCarrierValidator : AbstractValidator<RequireExternalCarrierCommand>
{
    public RequireExternalCarrierValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(ShipmentFields.ExternalCarrierReason.MaxLength);
}

internal sealed class RequireExternalCarrierHandler : IRequestHandler<RequireExternalCarrierCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly TimeProvider _timeProvider;

    public RequireExternalCarrierHandler(IShipmentRepository shipments, TimeProvider timeProvider)
    {
        _shipments = shipments;
        _timeProvider = timeProvider;
    }

    public async Task Handle(RequireExternalCarrierCommand request, CancellationToken ct)
    {
        var shipment = await _shipments.GetForUpdateAsync(request.ShipmentId, ct);
        shipment.RequireExternalCarrier(request.Reason, _timeProvider.UtcNow());
        await _shipments.SaveChangesAsync(ct);
    }
}
