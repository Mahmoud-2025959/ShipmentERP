using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Shipments;

public sealed record GetShipmentQuery(Guid Id) : IRequest<ShipmentDetailsDto>;

internal sealed class GetShipmentHandler : IRequestHandler<GetShipmentQuery, ShipmentDetailsDto>
{
    private readonly IApplicationDbContext _db;

    public GetShipmentHandler(IApplicationDbContext db) => _db = db;

    public async Task<ShipmentDetailsDto> Handle(GetShipmentQuery request, CancellationToken ct)
    {
        var s = await _db.Shipments.AsNoTracking()
            .Include(x => x.TrackingEvents)
            .Include(x => x.Assignments)
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw NotFoundException.For<Shipment>(request.Id);

        var orderNumber = await _db.SalesOrders.Where(o => o.Id == s.SalesOrderId).Select(o => o.Number).FirstAsync(ct);
        var customerName = await _db.Customers.Where(c => c.Id == s.CustomerId).Select(c => c.Name).FirstAsync(ct);
        var carriers = await LoadCarrierNamesAsync(s, ct);
        var drivers = await LoadDriverNamesAsync(s, ct);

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
                    a.DriverId, drivers.TryGetValue(a.DriverId, out var dn) ? dn : DisplayText.Unknown,
                    a.VehiclePlate, a.AssignedAtUtc, a.ReleasedAtUtc, a.IsActive))
                .ToList());
    }

    private Task<Dictionary<Guid, string>> LoadCarrierNamesAsync(Shipment shipment, CancellationToken ct)
    {
        var carrierIds = shipment.Assignments
            .Where(a => a.CarrierVendorId.HasValue)
            .Select(a => a.CarrierVendorId!.Value)
            .Distinct()
            .ToList();
        return _db.Vendors.Where(v => carrierIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Name, ct);
    }

    private Task<Dictionary<Guid, string>> LoadDriverNamesAsync(Shipment shipment, CancellationToken ct)
    {
        var driverIds = shipment.Assignments.Select(a => a.DriverId).Distinct().ToList();
        return (from d in _db.Drivers.Where(d => driverIds.Contains(d.Id))
                join e in _db.Employees on d.EmployeeId equals (Guid?)e.Id into emp
                from e in emp.DefaultIfEmpty()
                select new { d.Id, Name = e != null ? e.FirstName + DisplayText.NameSeparator + e.LastName : d.ExternalName })
            .ToDictionaryAsync(x => x.Id, x => x.Name ?? DisplayText.Unknown, ct);
    }
}
