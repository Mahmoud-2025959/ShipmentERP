using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Attendance;

public sealed record CheckOutCommand(Guid EmployeeId) : IRequest;

internal sealed class CheckOutValidator : AbstractValidator<CheckOutCommand>
{
    public CheckOutValidator() => RuleFor(x => x.EmployeeId).NotEmpty();
}

internal sealed class CheckOutHandler : IRequestHandler<CheckOutCommand>
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkSchedule _schedule;
    private readonly TimeProvider _timeProvider;

    public CheckOutHandler(IApplicationDbContext db, IWorkSchedule schedule, TimeProvider timeProvider)
    {
        _db = db;
        _schedule = schedule;
        _timeProvider = timeProvider;
    }

    public async Task Handle(CheckOutCommand request, CancellationToken ct)
    {
        var now = _timeProvider.UtcNow();
        var workDate = _schedule.LocalDate(now);

        var record = await _db.AttendanceRecords.FirstOrDefaultAsync(a => a.EmployeeId == request.EmployeeId && a.WorkDate == workDate, ct)
            ?? throw new BusinessRuleException(AttendanceErrors.NotCheckedIn);

        record.CheckOut(now);
        await _db.SaveChangesAsync(ct);
    }
}
