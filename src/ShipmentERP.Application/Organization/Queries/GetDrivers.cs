using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Application.Common.Models;

namespace ShipmentERP.Application.Organization;

public sealed record GetDriversQuery(bool? AvailableOnly, Guid? CarrierVendorId) : IRequest<IReadOnlyList<DriverDto>>;

internal sealed class GetDriversHandler : IRequestHandler<GetDriversQuery, IReadOnlyList<DriverDto>>
{
    private readonly IApplicationDbContext _db;

    public GetDriversHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<DriverDto>> Handle(GetDriversQuery request, CancellationToken ct)
    {
        var drivers = _db.Drivers.AsNoTracking();
        if (request.AvailableOnly == true) drivers = drivers.Where(d => d.IsAvailable);
        if (request.CarrierVendorId.HasValue) drivers = drivers.Where(d => d.CarrierVendorId == request.CarrierVendorId);

        // Internal drivers take their name from the employee record; external ones from the driver record.
        return await (
                from d in drivers
                join e in _db.Employees on d.EmployeeId equals (Guid?)e.Id into emp
                from e in emp.DefaultIfEmpty()
                join v in _db.Vendors on d.CarrierVendorId equals (Guid?)v.Id into ven
                from v in ven.DefaultIfEmpty()
                orderby d.Type, d.LicenseNumber
                select new DriverDto(
                    d.Id, d.Type,
                    e != null ? e.FirstName + DisplayText.NameSeparator + e.LastName : d.ExternalName!,
                    v != null ? v.Name : null,
                    d.LicenseNumber, d.LicenseExpiry, d.IsAvailable))
            .ToListAsync(ct);
    }
}
