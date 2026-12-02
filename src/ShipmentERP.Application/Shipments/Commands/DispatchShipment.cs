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
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Application.Shipments;

/// <summary>Dispatch without stored goods (cross-dock / direct pick-up). Stored goods go through the warehouse dispatch.</summary>
public sealed record DispatchShipmentCommand(Guid ShipmentId, Guid WarehouseId, string? Location) : IRequest;

internal sealed class DispatchShipmentHandler : IRequestHandler<DispatchShipmentCommand>
{
    private readonly IShipmentRepository _shipments;
    private readonly IWarehouseDirectory _warehouses;
    private readonly TimeProvider _timeProvider;

    public DispatchShipmentHandler(IShipmentRepository shipments, IWarehouseDirectory warehouses, TimeProvider timeProvider)
    {
        _shipments = shipments;
        _warehouses = warehouses;
        _timeProvider = timeProvider;
    }

    public async Task Handle(DispatchShipmentCommand request, CancellationToken ct)
    {
        if (!await _warehouses.IsActiveAsync(request.WarehouseId, ct))
            throw new BusinessRuleException(WarehouseErrors.Unavailable);

        var shipment = await _shipments.GetForUpdateAsync(request.ShipmentId, ct);
        shipment.AllocateWarehouse(request.WarehouseId);
        shipment.Dispatch(request.Location, _timeProvider.UtcNow());
        await _shipments.SaveChangesAsync(ct);
    }
}
