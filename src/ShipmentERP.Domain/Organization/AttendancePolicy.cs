namespace ShipmentERP.Domain.Organization;

/// <summary>Working-day rule: a check-in after the shift start plus the grace period is late.</summary>
public sealed record AttendancePolicy(TimeOnly ShiftStart, int GraceMinutes)
{
    public bool IsLate(TimeOnly localCheckIn) => localCheckIn > ShiftStart.AddMinutes(GraceMinutes);
}
