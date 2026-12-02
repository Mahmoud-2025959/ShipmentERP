using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Attendance;

/// <summary>The company's working-day rules and local time zone (configured, implemented by Infrastructure).</summary>
public interface IWorkSchedule
{
    AttendancePolicy Policy { get; }

    DateOnly LocalDate(DateTime utc);

    TimeOnly LocalTime(DateTime utc);
}
