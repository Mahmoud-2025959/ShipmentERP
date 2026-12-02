using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Attendance;

public sealed record GetAttendanceQuery(
    Guid? EmployeeId, Guid? DepartmentId, DateOnly? From, DateOnly? To, AttendanceStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<AttendanceRecordDto>>;

internal sealed class GetAttendanceHandler : IRequestHandler<GetAttendanceQuery, PagedResult<AttendanceRecordDto>>
{
    private readonly IApplicationDbContext _db;

    public GetAttendanceHandler(IApplicationDbContext db) => _db = db;

    public async Task<PagedResult<AttendanceRecordDto>> Handle(GetAttendanceQuery request, CancellationToken ct)
    {
        var rows =
            from a in _db.AttendanceRecords.AsNoTracking()
            join e in _db.Employees on a.EmployeeId equals e.Id
            join d in _db.Departments on e.DepartmentId equals d.Id
            select new { a, e.FirstName, e.LastName, e.DepartmentId, DepartmentName = d.Name };

        if (request.EmployeeId.HasValue) rows = rows.Where(r => r.a.EmployeeId == request.EmployeeId);
        if (request.DepartmentId.HasValue) rows = rows.Where(r => r.DepartmentId == request.DepartmentId);
        if (request.From.HasValue) rows = rows.Where(r => r.a.WorkDate >= request.From);
        if (request.To.HasValue) rows = rows.Where(r => r.a.WorkDate <= request.To);
        if (request.Status.HasValue) rows = rows.Where(r => r.a.Status == request.Status);

        var page = await rows.OrderByDescending(r => r.a.WorkDate).ThenBy(r => r.LastName)
            .ToPagedResultAsync(request.Page, request.PageSize, ct);

        // Worked hours come from the domain entity, not a second formula in SQL.
        return new PagedResult<AttendanceRecordDto>(
            page.Items.Select(r => new AttendanceRecordDto(
                r.a.Id, r.a.EmployeeId, string.Join(DisplayText.NameSeparator, r.FirstName, r.LastName), r.DepartmentName, r.a.WorkDate,
                r.a.Status, r.a.CheckInUtc, r.a.CheckOutUtc, r.a.WorkedHours, r.a.Note)).ToList(),
            page.Page, page.PageSize, page.TotalCount);
    }
}
