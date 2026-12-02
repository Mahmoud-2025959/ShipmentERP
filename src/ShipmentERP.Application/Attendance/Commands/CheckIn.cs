using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Attendance;

/// <summary>An employee starts the working day; a check-in after the shift start plus grace is recorded as late.</summary>
public sealed record CheckInCommand(Guid EmployeeId) : IRequest<Guid>;

internal sealed class CheckInValidator : AbstractValidator<CheckInCommand>
{
    public CheckInValidator() => RuleFor(x => x.EmployeeId).NotEmpty();
}

internal sealed class CheckInHandler : IRequestHandler<CheckInCommand, Guid>
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkSchedule _schedule;
    private readonly TimeProvider _timeProvider;

    public CheckInHandler(IApplicationDbContext db, IWorkSchedule schedule, TimeProvider timeProvider)
    {
        _db = db;
        _schedule = schedule;
        _timeProvider = timeProvider;
    }

    public async Task<Guid> Handle(CheckInCommand request, CancellationToken ct)
    {
        var now = _timeProvider.UtcNow();
        var workDate = _schedule.LocalDate(now);

        var employee = await _db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == request.EmployeeId, ct)
            ?? throw NotFoundException.For<Employee>(request.EmployeeId);
        if (await _db.AttendanceRecords.AnyAsync(a => a.EmployeeId == employee.Id && a.WorkDate == workDate, ct))
            throw new BusinessRuleException(AttendanceErrors.AlreadyRecorded);

        var record = AttendanceRecord.CheckIn(employee, workDate, now, _schedule.LocalTime(now), _schedule.Policy);
        _db.AttendanceRecords.Add(record);
        await _db.SaveChangesAsync(ct);
        return record.Id;
    }
}
