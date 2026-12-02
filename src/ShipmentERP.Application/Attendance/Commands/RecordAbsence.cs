using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Attendance;

/// <summary>HR records an absence or a leave day for an employee.</summary>
public sealed record RecordAbsenceCommand(Guid EmployeeId, DateOnly WorkDate, AttendanceStatus Status, string? Note) : IRequest<Guid>;

internal sealed class RecordAbsenceValidator : AbstractValidator<RecordAbsenceCommand>
{
    public RecordAbsenceValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(AttendanceFields.Note.MaxLength);
    }
}

internal sealed class RecordAbsenceHandler : IRequestHandler<RecordAbsenceCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public RecordAbsenceHandler(IApplicationDbContext db) => _db = db;

    public async Task<Guid> Handle(RecordAbsenceCommand request, CancellationToken ct)
    {
        if (!await _db.Employees.AnyAsync(e => e.Id == request.EmployeeId, ct))
            throw NotFoundException.For<Employee>(request.EmployeeId);
        if (await _db.AttendanceRecords.AnyAsync(a => a.EmployeeId == request.EmployeeId && a.WorkDate == request.WorkDate, ct))
            throw new BusinessRuleException(AttendanceErrors.AlreadyRecorded);

        var record = AttendanceRecord.RecordAbsence(request.EmployeeId, request.WorkDate, request.Status, request.Note);
        _db.AttendanceRecords.Add(record);
        await _db.SaveChangesAsync(ct);
        return record.Id;
    }
}
