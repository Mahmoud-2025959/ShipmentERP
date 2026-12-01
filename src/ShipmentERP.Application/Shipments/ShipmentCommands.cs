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

namespace ShipmentERP.Application.Shipments;

/// <summary>Step 4: Operations converts a confirmed sales order into a shipment.</summary>
public sealed record CreateShipmentFromSalesOrderCommand(Guid SalesOrderId, DateOnly? PlannedPickupDate, DateOnly PlannedDeliveryDate)
    : IRequest<CreatedResponse>;

/// <summary>No own capacity: hand over to Procurement to source an external carrier.</summary>
public sealed record RequireExternalCarrierCommand(Guid ShipmentId, string Reason) : IRequest;

public sealed record AssignShipmentCommand(Guid ShipmentId, Guid? CarrierVendorId, Guid DriverId, string? VehiclePlate) : IRequest;

public sealed record DispatchShipmentCommand(Guid ShipmentId, Guid WarehouseId, string? Location) : IRequest;

public sealed record UpdateShipmentStatusCommand(Guid ShipmentId, ShipmentStatus Status, string? Location, string? Note) : IRequest;

public sealed record ReportShipmentDelayCommand(Guid ShipmentId, string Reason, string? Location, DateOnly? NewPlannedDeliveryDate) : IRequest;

public sealed record ConfirmDeliveryCommand(Guid ShipmentId, string ReceivedByName, string? ProofOfDeliveryReference, string? Location) : IRequest;

public sealed record CancelShipmentCommand(Guid ShipmentId, string Reason) : IRequest;

internal sealed class CreateShipmentValidator : AbstractValidator<CreateShipmentFromSalesOrderCommand>
{
    public CreateShipmentValidator()
    {
        RuleFor(x => x.SalesOrderId).NotEmpty();
        RuleFor(x => x.PlannedDeliveryDate)
            .GreaterThanOrEqualTo(x => x.PlannedPickupDate ?? DateOnly.MinValue)
            .WithMessage("Planned delivery cannot be before planned pickup.");
    }
}

internal sealed class AssignShipmentValidator : AbstractValidator<AssignShipmentCommand>
{
    public AssignShipmentValidator()
    {
        RuleFor(x => x.DriverId).NotEmpty();
        RuleFor(x => x.VehiclePlate).MaximumLength(20);
    }
}

internal sealed class UpdateShipmentStatusValidator : AbstractValidator<UpdateShipmentStatusCommand>
{
    public UpdateShipmentStatusValidator()
    {
        RuleFor(x => x.Status)
            .Must(s => s is ShipmentStatus.InTransit or ShipmentStatus.OutForDelivery)
            .WithMessage("Use this endpoint for InTransit / OutForDelivery. Dispatch, delay, delivery and cancellation have dedicated endpoints.");
    }
}

internal sealed class ReasonValidators :
    AbstractValidator<RequireExternalCarrierCommand>
{
    public ReasonValidators() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
}

internal sealed class ReportDelayValidator : AbstractValidator<ReportShipmentDelayCommand>
{
    public ReportDelayValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
}

internal sealed class ConfirmDeliveryValidator : AbstractValidator<ConfirmDeliveryCommand>
{
    public ConfirmDeliveryValidator() => RuleFor(x => x.ReceivedByName).NotEmpty().MaximumLength(150);
}

internal sealed class CancelShipmentValidator : AbstractValidator<CancelShipmentCommand>
{
    public CancelShipmentValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
}

internal sealed class ShipmentCommandHandlers :
    IRequestHandler<CreateShipmentFromSalesOrderCommand, CreatedResponse>,
    IRequestHandler<RequireExternalCarrierCommand>,
    IRequestHandler<AssignShipmentCommand>,
    IRequestHandler<DispatchShipmentCommand>,
    IRequestHandler<UpdateShipmentStatusCommand>,
    IRequestHandler<ReportShipmentDelayCommand>,
    IRequestHandler<ConfirmDeliveryCommand>,
    IRequestHandler<CancelShipmentCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;
    private readonly TimeProvider _timeProvider;

    public ShipmentCommandHandlers(IApplicationDbContext db, IDocumentNumberGenerator numbers, TimeProvider timeProvider)
    {
        _db = db;
        _numbers = numbers;
        _timeProvider = timeProvider;
    }

    private DateTime Now => _timeProvider.GetUtcNow().UtcDateTime;

    public async Task<CreatedResponse> Handle(CreateShipmentFromSalesOrderCommand request, CancellationToken ct)
    {
        var order = await _db.SalesOrders.FirstOrDefaultAsync(o => o.Id == request.SalesOrderId, ct)
            ?? throw new NotFoundException("SalesOrder", request.SalesOrderId);

        var number = await _numbers.NextAsync(DocumentSequence.Shipment, ct);
        var shipment = Shipment.CreateFromSalesOrder(
            order, number, request.PlannedPickupDate ?? order.RequestedPickupDate, request.PlannedDeliveryDate, Now);

        _db.Shipments.Add(shipment);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(shipment.Id, shipment.Number);
    }

    public async Task Handle(RequireExternalCarrierCommand request, CancellationToken ct)
    {
        var shipment = await LoadAsync(request.ShipmentId, ct);
        shipment.RequireExternalCarrier(request.Reason, Now);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Handle(AssignShipmentCommand request, CancellationToken ct)
    {
        var shipment = await LoadAsync(request.ShipmentId, ct);
        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.Id == request.DriverId, ct)
            ?? throw new NotFoundException(nameof(Driver), request.DriverId);

        if (request.CarrierVendorId.HasValue)
        {
            var carrier = await _db.Vendors.FirstOrDefaultAsync(v => v.Id == request.CarrierVendorId, ct)
                ?? throw new NotFoundException("Vendor", request.CarrierVendorId.Value);
            if (!carrier.IsCarrier)
                throw new BusinessRuleException("Shipment.NotACarrier", $"Vendor {carrier.Code} is not a carrier.");
            carrier.EnsureCanReceiveOrders();

            if (driver.Type != DriverType.External || driver.CarrierVendorId != carrier.Id)
                throw new BusinessRuleException("Shipment.DriverNotFromCarrier", "The driver must belong to the selected carrier.");
        }
        else if (driver.Type != DriverType.Internal)
        {
            throw new BusinessRuleException("Shipment.CarrierRequired", "External drivers can only be assigned together with their carrier.");
        }

        var previousDriverId = shipment.ActiveAssignment?.DriverId;
        if (previousDriverId != driver.Id)
            driver.EnsureCanDrive(shipment.PlannedPickupDate);

        shipment.Assign(request.CarrierVendorId, driver.Id, request.VehiclePlate, Now);
        driver.MarkBusy();
        await ReleaseDriverAsync(previousDriverId, except: driver.Id, ct);

        await _db.SaveChangesAsync(ct);
    }

    public async Task Handle(DispatchShipmentCommand request, CancellationToken ct)
    {
        var shipment = await LoadAsync(request.ShipmentId, ct);
        shipment.AllocateWarehouse(request.WarehouseId);
        shipment.Dispatch(request.Location, Now);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Handle(UpdateShipmentStatusCommand request, CancellationToken ct)
    {
        var shipment = await LoadAsync(request.ShipmentId, ct);
        switch (request.Status)
        {
            case ShipmentStatus.InTransit:
                shipment.MarkInTransit(request.Location, request.Note, Now);
                break;
            case ShipmentStatus.OutForDelivery:
                shipment.MarkOutForDelivery(request.Location, Now);
                break;
            default:
                throw new BusinessRuleException("Shipment.UnsupportedStatus", $"Status {request.Status} cannot be set directly.");
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task Handle(ReportShipmentDelayCommand request, CancellationToken ct)
    {
        var shipment = await LoadAsync(request.ShipmentId, ct);
        shipment.ReportDelay(request.Reason, request.Location, request.NewPlannedDeliveryDate, Now);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Handle(ConfirmDeliveryCommand request, CancellationToken ct)
    {
        var shipment = await LoadAsync(request.ShipmentId, ct);
        var driverId = shipment.ActiveAssignment?.DriverId;

        shipment.ConfirmDelivery(request.ReceivedByName, request.ProofOfDeliveryReference, request.Location, Now);
        await ReleaseDriverAsync(driverId, except: null, ct);

        await _db.SaveChangesAsync(ct);
    }

    public async Task Handle(CancelShipmentCommand request, CancellationToken ct)
    {
        var shipment = await LoadAsync(request.ShipmentId, ct);
        var driverId = shipment.ActiveAssignment?.DriverId;

        shipment.Cancel(request.Reason, Now);
        await ReleaseDriverAsync(driverId, except: null, ct);

        await _db.SaveChangesAsync(ct);
    }

    private async Task ReleaseDriverAsync(Guid? driverId, Guid? except, CancellationToken ct)
    {
        if (driverId is null || driverId == except) return;
        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.Id == driverId, ct);
        driver?.MarkAvailable();
    }

    private async Task<Shipment> LoadAsync(Guid id, CancellationToken ct) =>
        await _db.Shipments
            .Include(s => s.Assignments)
            .Include(s => s.TrackingEvents)
            .FirstOrDefaultAsync(s => s.Id == id, ct)
        ?? throw new NotFoundException(nameof(Shipment), id);
}
