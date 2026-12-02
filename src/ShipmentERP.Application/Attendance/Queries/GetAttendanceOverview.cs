using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Attendance;

/// <summary>Attendance overview per employee for a period (defaults to the last 30 days).</summary>
public sealed record GetAttendanceOverviewQuery(DateOnly? From, DateOnly? To, Guid? DepartmentId) : IRequest<AttendanceOverviewDto>;

internal sealed class GetAttendanceOverviewValidator : AbstractValidator<GetAttendanceOverviewQuery>
{
    public GetAttendanceOverviewValidator() =>
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From.HasValue && x.To.HasValue);
}

internal sealed class GetAttendanceOverviewHandler : IRequestHandler<GetAttendanceOverviewQuery, AttendanceOverviewDto>
{
    private const int DefaultPeriodDays = 30;
    private const int RateDecimals = 4;

    private readonly IApplicationDbContext _db;
    private readonly IWorkSchedule _schedule;
    private readonly TimeProvider _timeProvider;

    public GetAttendanceOverviewHandler(IApplicationDbContext db, IWorkSchedule schedule, TimeProvider timeProvider)
    {
        _db = db;
        _schedule = schedule;
        _timeProvider = timeProvider;
    }

    public async Task<AttendanceOverviewDto> Handle(GetAttendanceOverviewQuery request, CancellationToken ct)
    {
        var to = request.To ?? _schedule.LocalDate(_timeProvider.GetUtcNow().UtcDateTime);
        var from = request.From ?? to.AddDays(-DefaultPeriodDays);

        var employees = await (
            from e in _db.Employees.AsNoTracking()
            join d in _db.Departments on e.DepartmentId equals d.Id
            where e.Status != EmploymentStatus.Terminated && (request.DepartmentId == null || e.DepartmentId == request.DepartmentId)
            orderby d.Name, e.LastName
            select new { e.Id, e.FirstName, e.LastName, DepartmentName = d.Name })
            .ToListAsync(ct);

        var ids = employees.Select(e => e.Id).ToArray();
        var records = await _db.AttendanceRecords.AsNoTracking()
            .Where(a => ids.Contains(a.EmployeeId) && a.WorkDate >= from && a.WorkDate <= to)
            .ToListAsync(ct);

        var rows = employees.Select(e =>
        {
            var mine = records.Where(r => r.EmployeeId == e.Id).ToList();
            int CountOf(AttendanceStatus status) => mine.Count(r => r.Status == status);
            var attended = CountOf(AttendanceStatus.Present) + CountOf(AttendanceStatus.Late);
            var expected = attended + CountOf(AttendanceStatus.Absent);

            return new EmployeeAttendanceDto(
                e.Id, string.Join(DisplayText.NameSeparator, e.FirstName, e.LastName), e.DepartmentName,
                CountOf(AttendanceStatus.Present), CountOf(AttendanceStatus.Late), CountOf(AttendanceStatus.Absent), CountOf(AttendanceStatus.OnLeave),
                mine.Sum(r => r.WorkedHours),
                expected == default ? decimal.Zero : Math.Round(attended / (decimal)expected, RateDecimals));
        }).ToList();

        return new AttendanceOverviewDto(from, to, rows);
    }
}
