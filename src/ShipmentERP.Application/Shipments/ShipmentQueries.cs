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

public sealed record GetShipmentsQuery(
    ShipmentStatus? Status, Guid? CustomerId, Guid? CarrierVendorId, string? Search, bool? DelayedOnly,
    int Page = 1, int PageSize = 20) : IRequest<PagedResult<ShipmentListItemDto>>;

public sealed record GetShipmentQuery(Guid Id) : IRequest<ShipmentDetailsDto>;

internal sealed class ShipmentQueryHandlers :
    IRequestHandler<GetShipmentsQuery, PagedResult<ShipmentListItemDto>>,
    IRequestHandler<GetShipmentQuery, ShipmentDetailsDto>
{
    private readonly IApplicationDbContext _db;

    public ShipmentQueryHandlers(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<ShipmentListItemDto>> Handle(GetShipmentsQuery request, CancellationToken ct)
    {
        var shipments = _db.Shipments.AsNoTracking();
        if (request.Status.HasValue) shipments = shipments.Where(s => s.Status == request.Status);
        if (request.CustomerId.HasValue) shipments = shipments.Where(s => s.CustomerId == request.CustomerId);
        if (request.DelayedOnly == true) shipments = shipments.Where(s => s.Status == ShipmentStatus.Delayed);
        if (request.CarrierVendorId.HasValue)
            shipments = shipments.Where(s => s.Assignments.Any(a => a.IsActive && a.CarrierVendorId == request.CarrierVendorId));
        if (!string.IsNullOrWhiteSpace(request.Search))
            shipments = shipments.Where(s => s.Number.Contains(request.Search) || s.Destination.City.Contains(request.Search));

        return (from s in shipments
                join o in _db.SalesOrders on s.SalesOrderId equals o.Id
                join c in _db.Customers on s.CustomerId equals c.Id
                let carrierId = s.Assignments.Where(a => a.IsActive).Select(a => a.CarrierVendorId).FirstOrDefault()
                orderby s.CreatedAtUtc descending
                select new ShipmentListItemDto(
                    s.Id, s.Number, o.Number, s.CustomerId, c.Name, s.Origin.City, s.Destination.City, s.Status,
                    s.PlannedPickupDate, s.PlannedDeliveryDate, s.DeliveredAtUtc, s.RequiresExternalCarrier,
                    _db.Vendors.Where(v => v.Id == carrierId).Select(v => v.Name).FirstOrDefault()))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }

    public async Task<ShipmentDetailsDto> Handle(GetShipmentQuery request, CancellationToken ct)
    {
        var s = await _db.Shipments.AsNoTracking()
            .Include(x => x.TrackingEvents)
            .Include(x => x.Assignments)
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException(nameof(Shipment), request.Id);

        var orderNumber = await _db.SalesOrders.Where(o => o.Id == s.SalesOrderId).Select(o => o.Number).FirstAsync(ct);
        var customerName = await _db.Customers.Where(c => c.Id == s.CustomerId).Select(c => c.Name).FirstAsync(ct);

        var carrierIds = s.Assignments.Where(a => a.CarrierVendorId.HasValue).Select(a => a.CarrierVendorId!.Value).Distinct().ToList();
        var carriers = await _db.Vendors.Where(v => carrierIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Name, ct);

        var driverIds = s.Assignments.Select(a => a.DriverId).Distinct().ToList();
        var drivers = await (
                from d in _db.Drivers.Where(d => driverIds.Contains(d.Id))
                join e in _db.Employees on d.EmployeeId equals (Guid?)e.Id into emp
                from e in emp.DefaultIfEmpty()
                select new { d.Id, Name = e != null ? e.FirstName + " " + e.LastName : d.ExternalName })
            .ToDictionaryAsync(x => x.Id, x => x.Name ?? "Unknown", ct);

        return new ShipmentDetailsDto(
            s.Id, s.Number, s.SalesOrderId, orderNumber, s.CustomerId, customerName,
            AddressDto.From(s.Origin), AddressDto.From(s.Destination), CargoDto.From(s.Cargo),
            s.PlannedPickupDate, s.PlannedDeliveryDate, s.DispatchedAtUtc, s.DeliveredAtUtc,
            s.Status, s.IsLate, s.RequiresExternalCarrier, s.OriginWarehouseId,
            s.DelayReason, s.ReceivedByName, s.ProofOfDeliveryReference, s.CancellationReason,
            ShipmentLifecycle.NextStatuses(s.Status),
            s.TrackingEvents.OrderBy(t => t.OccurredAtUtc)
                .Select(t => new TrackingEventDto(t.Status, t.Location, t.Note, t.OccurredAtUtc)).ToList(),
            s.Assignments.OrderBy(a => a.AssignedAtUtc)
                .Select(a => new AssignmentDto(
                    a.Id, a.CarrierVendorId,
                    a.CarrierVendorId.HasValue && carriers.TryGetValue(a.CarrierVendorId.Value, out var cn) ? cn : null,
                    a.DriverId, drivers.TryGetValue(a.DriverId, out var dn) ? dn : "Unknown",
                    a.VehiclePlate, a.AssignedAtUtc, a.ReleasedAtUtc, a.IsActive))
                .ToList());
    }
}
