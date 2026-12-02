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

public sealed record DispatchShipmentCommand(Guid ShipmentId, Guid WarehouseId, string? Location) : IRequest;

internal sealed class DispatchShipmentHandler : IRequestHandler<DispatchShipmentCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly TimeProvider _timeProvider;

    public DispatchShipmentHandler(IShipmentRepository shipments, TimeProvider timeProvider)
    {
        _shipments = shipments;
        _timeProvider = timeProvider;
    }

    public async Task Handle(DispatchShipmentCommand request, CancellationToken ct)
    {
        var shipment = await _shipments.GetForUpdateAsync(request.ShipmentId, ct);
        shipment.AllocateWarehouse(request.WarehouseId);
        shipment.Dispatch(request.Location, _timeProvider.UtcNow());
        await _shipments.SaveChangesAsync(ct);
    }
}
