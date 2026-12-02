using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Application.Common.Models;

namespace ShipmentERP.Application.Organization;

public sealed record GetDepartmentsQuery : IRequest<IReadOnlyList<DepartmentDto>>;

internal sealed class GetDepartmentsHandler : IRequestHandler<GetDepartmentsQuery, IReadOnlyList<DepartmentDto>>
{
    private readonly IApplicationDbContext _db;

    public GetDepartmentsHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<DepartmentDto>> Handle(GetDepartmentsQuery request, CancellationToken ct) =>
        await _db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.Id, d.Code, d.Name, d.IsActive,
                _db.Employees.Count(e => e.DepartmentId == d.Id && e.Status != EmploymentStatus.Terminated)))
            .ToListAsync(ct);
}
