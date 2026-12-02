using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Organization;

/// <summary>One employee's attendance on one working day (check-in/out, or an absence or leave day).</summary>
public sealed class AttendanceRecord : AuditableEntity
{
    private const int HoursDecimals = 2;

    private static readonly AttendanceStatus[] AbsenceStatuses = { AttendanceStatus.Absent, AttendanceStatus.OnLeave };

    public Guid EmployeeId { get; private set; }
    public DateOnly WorkDate { get; private set; }
    public AttendanceStatus Status { get; private set; }
    public DateTime? CheckInUtc { get; private set; }
    public DateTime? CheckOutUtc { get; private set; }
    public string? Note { get; private set; }

    public decimal WorkedHours => CheckInUtc.HasValue && CheckOutUtc.HasValue
        ? Math.Round((decimal)(CheckOutUtc.Value - CheckInUtc.Value).TotalHours, HoursDecimals)
        : decimal.Zero;

    private AttendanceRecord() { }

    /// <param name="localCheckIn">Check-in time in the company's time zone, compared with the shift start.</param>
    public static AttendanceRecord CheckIn(Employee employee, DateOnly workDate, DateTime nowUtc, TimeOnly localCheckIn, AttendancePolicy policy)
    {
        if (employee.Status != EmploymentStatus.Active)
            throw new BusinessRuleException(AttendanceErrors.EmployeeNotActive);

        return new AttendanceRecord
        {
            EmployeeId = employee.Id,
            WorkDate = workDate,
            CheckInUtc = nowUtc,
            Status = policy.IsLate(localCheckIn) ? AttendanceStatus.Late : AttendanceStatus.Present
        };
    }

    public static AttendanceRecord RecordAbsence(Guid employeeId, DateOnly workDate, AttendanceStatus status, string? note)
    {
        if (!AbsenceStatuses.Contains(status))
            throw new BusinessRuleException(AttendanceErrors.NotAnAbsence(status));

        return new AttendanceRecord
        {
            EmployeeId = Guard.NotEmpty(employeeId, AttendanceFields.EmployeeId),
            WorkDate = workDate,
            Status = status,
            Note = Guard.Optional(note, AttendanceFields.Note)
        };
    }

    public void CheckOut(DateTime nowUtc)
    {
        if (CheckInUtc is null)
            throw new BusinessRuleException(AttendanceErrors.NotCheckedIn);
        if (CheckOutUtc.HasValue)
            throw new BusinessRuleException(AttendanceErrors.AlreadyCheckedOut);
        if (nowUtc < CheckInUtc.Value)
            throw new BusinessRuleException(AttendanceErrors.CheckOutBeforeCheckIn);

        CheckOutUtc = nowUtc;
    }
}

public static class AttendanceFields
{
    public static readonly Field EmployeeId = Field.Of<AttendanceRecord>(nameof(AttendanceRecord.EmployeeId));
    public static readonly TextField Note = TextField.Of<AttendanceRecord>(nameof(AttendanceRecord.Note), FieldLengths.Reason);
}

public static class AttendanceErrors
{
    public static readonly Error EmployeeNotActive = Error.For<AttendanceRecord>(
        nameof(EmployeeNotActive), "Only active employees can check in.");

    public static readonly Error AlreadyRecorded = Error.For<AttendanceRecord>(
        nameof(AlreadyRecorded), "Attendance for this employee and day is already recorded.");

    public static readonly Error NotCheckedIn = Error.For<AttendanceRecord>(nameof(NotCheckedIn), "The employee has not checked in.");

    public static readonly Error AlreadyCheckedOut = Error.For<AttendanceRecord>(nameof(AlreadyCheckedOut), "The employee has already checked out.");

    public static readonly Error CheckOutBeforeCheckIn = Error.For<AttendanceRecord>(
        nameof(CheckOutBeforeCheckIn), "Check-out cannot be before check-in.");

    public static Error NotAnAbsence(AttendanceStatus status) => Error.For<AttendanceRecord>(
        nameof(NotAnAbsence), $"{status} is not an absence; use check-in instead.");
}
