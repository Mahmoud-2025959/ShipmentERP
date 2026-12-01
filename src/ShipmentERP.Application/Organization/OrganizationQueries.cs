using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Organization;

public sealed record DepartmentDto(Guid Id, string Code, string Name, bool IsActive, int EmployeeCount);

public sealed record EmployeeDto(Guid Id, string EmployeeNumber, string FullName, string Email, string Department, string JobTitle, EmploymentStatus Status);

public sealed record DriverDto(Guid Id, DriverType Type, string Name, string? CarrierName, string LicenseNumber, DateOnly LicenseExpiry, bool IsAvailable);

public sealed record GetDepartmentsQuery : IRequest<IReadOnlyList<DepartmentDto>>;

public sealed record GetEmployeesQuery(Guid? DepartmentId) : IRequest<IReadOnlyList<EmployeeDto>>;

public sealed record GetDriversQuery(bool? AvailableOnly, Guid? CarrierVendorId) : IRequest<IReadOnlyList<DriverDto>>;

internal sealed class OrganizationQueryHandlers :
    IRequestHandler<GetDepartmentsQuery, IReadOnlyList<DepartmentDto>>,
    IRequestHandler<GetEmployeesQuery, IReadOnlyList<EmployeeDto>>,
    IRequestHandler<GetDriversQuery, IReadOnlyList<DriverDto>>
{
    private readonly IApplicationDbContext _db;

    public OrganizationQueryHandlers(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<DepartmentDto>> Handle(GetDepartmentsQuery request, CancellationToken ct) =>
        await _db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.Id, d.Code, d.Name, d.IsActive,
                _db.Employees.Count(e => e.DepartmentId == d.Id && e.Status != EmploymentStatus.Terminated)))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<EmployeeDto>> Handle(GetEmployeesQuery request, CancellationToken ct)
    {
        var employees = _db.Employees.AsNoTracking();
        if (request.DepartmentId.HasValue)
            employees = employees.Where(e => e.DepartmentId == request.DepartmentId);

        return await (
                from e in employees
                join d in _db.Departments on e.DepartmentId equals d.Id
                join p in _db.JobPositions on e.JobPositionId equals p.Id
                orderby e.EmployeeNumber
                select new EmployeeDto(e.Id, e.EmployeeNumber, e.FirstName + " " + e.LastName, e.Email, d.Name, p.Title, e.Status))
            .ToListAsync(ct);
    }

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
                    e != null ? e.FirstName + " " + e.LastName : d.ExternalName!,
                    v != null ? v.Name : null,
                    d.LicenseNumber, d.LicenseExpiry, d.IsAvailable))
            .ToListAsync(ct);
    }
}
