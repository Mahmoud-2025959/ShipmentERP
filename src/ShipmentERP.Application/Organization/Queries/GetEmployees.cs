using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Application.Common.Models;

namespace ShipmentERP.Application.Organization;

public sealed record GetEmployeesQuery(Guid? DepartmentId) : IRequest<IReadOnlyList<EmployeeDto>>;

internal sealed class GetEmployeesHandler : IRequestHandler<GetEmployeesQuery, IReadOnlyList<EmployeeDto>>
{
    private readonly IApplicationDbContext _db;

    public GetEmployeesHandler(IApplicationDbContext db) => _db = db;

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
                select new EmployeeDto(
                    e.Id, e.EmployeeNumber, e.FirstName + DisplayText.NameSeparator + e.LastName, e.Email, d.Name, p.Title, e.Status))
            .ToListAsync(ct);
    }
}
