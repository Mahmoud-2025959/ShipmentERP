using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;

namespace ShipmentERP.Application.Organization;

public sealed record JobPositionDto(Guid Id, Guid DepartmentId, string DepartmentName, string Title, int Employees);

public sealed record GetJobPositionsQuery(Guid? DepartmentId) : IRequest<IReadOnlyList<JobPositionDto>>;

internal sealed class GetJobPositionsHandler : IRequestHandler<GetJobPositionsQuery, IReadOnlyList<JobPositionDto>>
{
    private readonly IApplicationDbContext _db;

    public GetJobPositionsHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<JobPositionDto>> Handle(GetJobPositionsQuery request, CancellationToken ct)
    {
        var positions = _db.JobPositions.AsNoTracking();
        if (request.DepartmentId.HasValue) positions = positions.Where(p => p.DepartmentId == request.DepartmentId);

        return await (
            from p in positions
            join d in _db.Departments on p.DepartmentId equals d.Id
            orderby d.Name, p.Title
            select new JobPositionDto(p.Id, d.Id, d.Name, p.Title, _db.Employees.Count(e => e.JobPositionId == p.Id)))
            .ToListAsync(ct);
    }
}
