using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Organization;

public sealed record EmployeeDriverDto(Guid DriverId, string LicenseNumber, DateOnly LicenseExpiry, bool IsAvailable);

/// <summary>A shipment the employee was assigned to as driver (employee assignments).</summary>
public sealed record EmployeeAssignmentDto(
    Guid ShipmentId, string ShipmentNumber, ShipmentStatus ShipmentStatus, DateTime AssignedAtUtc, DateTime? ReleasedAtUtc, bool IsActive);

public sealed record EmployeeDetailsDto(
    Guid Id, string EmployeeNumber, string FirstName, string LastName, string FullName, string Email, string? Phone,
    Guid DepartmentId, string DepartmentName, Guid JobPositionId, string JobTitle, DateOnly HireDate, EmploymentStatus Status,
    EmployeeDriverDto? Driver, IReadOnlyList<EmployeeAssignmentDto> RecentAssignments);

public sealed record GetEmployeeQuery(Guid EmployeeId) : IRequest<EmployeeDetailsDto>;

internal sealed class GetEmployeeHandler : IRequestHandler<GetEmployeeQuery, EmployeeDetailsDto>
{
    private const int RecentAssignmentCount = 20;

    private readonly IApplicationDbContext _db;

    public GetEmployeeHandler(IApplicationDbContext db) => _db = db;

    public async Task<EmployeeDetailsDto> Handle(GetEmployeeQuery request, CancellationToken ct)
    {
        var employee = await (
            from e in _db.Employees.AsNoTracking()
            join d in _db.Departments on e.DepartmentId equals d.Id
            join p in _db.JobPositions on e.JobPositionId equals p.Id
            where e.Id == request.EmployeeId
            select new { e, DepartmentName = d.Name, p.Title })
            .FirstOrDefaultAsync(ct)
            ?? throw NotFoundException.For<Employee>(request.EmployeeId);

        var driver = await _db.Drivers.AsNoTracking()
            .Where(d => d.EmployeeId == request.EmployeeId)
            .Select(d => new EmployeeDriverDto(d.Id, d.LicenseNumber, d.LicenseExpiry, d.IsAvailable))
            .FirstOrDefaultAsync(ct);

        var assignments = driver is null
            ? new List<EmployeeAssignmentDto>()
            : await _db.Shipments.AsNoTracking()
                .SelectMany(s => s.Assignments.Where(a => a.DriverId == driver.DriverId), (s, a) => new { s, a })
                .OrderByDescending(x => x.a.AssignedAtUtc)
                .Take(RecentAssignmentCount)
                .Select(x => new EmployeeAssignmentDto(x.s.Id, x.s.Number, x.s.Status, x.a.AssignedAtUtc, x.a.ReleasedAtUtc, x.a.IsActive))
                .ToListAsync(ct);

        var found = employee.e;
        return new EmployeeDetailsDto(
            found.Id, found.EmployeeNumber, found.FirstName, found.LastName, found.FullName, found.Email, found.Phone, found.DepartmentId,
            employee.DepartmentName, found.JobPositionId, employee.Title, found.HireDate, found.Status, driver, assignments);
    }
}
