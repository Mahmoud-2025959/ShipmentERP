using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Shipments;

public sealed record ShipmentListItemDto(
    Guid Id, string Number, string SalesOrderNumber, Guid CustomerId, string CustomerName, string OriginCity, string DestinationCity,
    ShipmentStatus Status, DateOnly PlannedPickupDate, DateOnly PlannedDeliveryDate, DateTime? DeliveredAtUtc,
    bool RequiresExternalCarrier, string? CarrierName);

public sealed record TrackingEventDto(ShipmentStatus Status, string? Location, string? Note, DateTime OccurredAtUtc);

public sealed record AssignmentDto(Guid Id, Guid? CarrierVendorId, string? CarrierName, Guid DriverId, string DriverName,
    string? VehiclePlate, DateTime AssignedAtUtc, DateTime? ReleasedAtUtc, bool IsActive);

public sealed record ShipmentDetailsDto(
    Guid Id, string Number, Guid SalesOrderId, string SalesOrderNumber, Guid CustomerId, string CustomerName,
    AddressDto Origin, AddressDto Destination, CargoDto Cargo,
    DateOnly PlannedPickupDate, DateOnly PlannedDeliveryDate, DateTime? DispatchedAtUtc, DateTime? DeliveredAtUtc,
    ShipmentStatus Status, bool IsLate, bool RequiresExternalCarrier, Guid? OriginWarehouseId,
    string? DelayReason, string? ReceivedByName, string? ProofOfDeliveryReference, string? CancellationReason,
    IReadOnlyCollection<ShipmentStatus> AllowedNextStatuses,
    IReadOnlyList<TrackingEventDto> Tracking, IReadOnlyList<AssignmentDto> Assignments);
