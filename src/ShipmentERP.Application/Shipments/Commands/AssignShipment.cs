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

public sealed record AssignShipmentCommand(Guid ShipmentId, Guid? CarrierVendorId, Guid DriverId, string? VehiclePlate) : IRequest;

internal sealed class AssignShipmentValidator : AbstractValidator<AssignShipmentCommand>
{
    public AssignShipmentValidator()
    {
        RuleFor(x => x.DriverId).NotEmpty();
        RuleFor(x => x.VehiclePlate).MaximumLength(ShipmentAssignmentFields.VehiclePlate.MaxLength);
    }
}

internal sealed class AssignShipmentHandler : IRequestHandler<AssignShipmentCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly IShipmentRepository _shipments;
    private readonly IDriverAvailability _drivers;
    private readonly ICarrierPurchaseVerifier _purchases;
    private readonly TimeProvider _timeProvider;

    public AssignShipmentHandler(
        IApplicationDbContext db, IShipmentRepository shipments, IDriverAvailability drivers, ICarrierPurchaseVerifier purchases,
        TimeProvider timeProvider)
    {
        _db = db;
        _shipments = shipments;
        _drivers = drivers;
        _purchases = purchases;
        _timeProvider = timeProvider;
    }

    public async Task Handle(AssignShipmentCommand request, CancellationToken ct)
    {
        var shipment = await _shipments.GetForUpdateAsync(request.ShipmentId, ct);
        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.Id == request.DriverId, ct)
            ?? throw NotFoundException.For<Driver>(request.DriverId);

        await EnsureDriverMatchesCarrierAsync(driver, request.CarrierVendorId, ct);

        // Step 9: an external carrier can only be assigned after Procurement's purchase order is approved.
        if (request.CarrierVendorId.HasValue &&
            !await _purchases.HasApprovedOrderAsync(shipment.Id, request.CarrierVendorId.Value, ct))
            throw new BusinessRuleException(ShipmentErrors.CarrierNotOrdered);

        var previousDriverId = shipment.ActiveAssignment?.DriverId;
        if (previousDriverId != driver.Id)
            driver.EnsureCanDrive(shipment.PlannedPickupDate);

        shipment.Assign(request.CarrierVendorId, driver.Id, request.VehiclePlate, _timeProvider.UtcNow());
        driver.MarkBusy();

        if (previousDriverId != driver.Id)
            await _drivers.ReleaseAsync(previousDriverId, ct);

        await _shipments.SaveChangesAsync(ct);
    }

    private async Task EnsureDriverMatchesCarrierAsync(Driver driver, Guid? carrierVendorId, CancellationToken ct)
    {
        if (carrierVendorId is null)
        {
            if (driver.Type != DriverType.Internal)
                throw new BusinessRuleException(ShipmentErrors.ExternalDriverNeedsCarrier);
            return;
        }

        var carrier = await _db.Vendors.FirstOrDefaultAsync(v => v.Id == carrierVendorId, ct)
            ?? throw NotFoundException.For<Vendor>(carrierVendorId.Value);
        if (!carrier.IsCarrier)
            throw new BusinessRuleException(ShipmentErrors.NotACarrier(carrier.Code));
        carrier.EnsureCanReceiveOrders();

        if (driver.Type != DriverType.External || driver.CarrierVendorId != carrier.Id)
            throw new BusinessRuleException(ShipmentErrors.DriverNotFromCarrier);
    }
}
