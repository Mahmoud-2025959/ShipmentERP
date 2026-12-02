using Microsoft.Extensions.Options;
using ShipmentERP.Application.Attendance;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Infrastructure.Services;

/// <summary>Working-day settings (section <see cref="SectionName"/>).</summary>
public sealed class WorkScheduleOptions
{
    public const string SectionName = "WorkSchedule";
    private const int DefaultShiftStartHour = 9;
    private const int DefaultGraceMinutes = 15;

    /// <summary>IANA or Windows time-zone id of the company (e.g. Africa/Cairo).</summary>
    public string TimeZone { get; init; } = TimeZoneInfo.Utc.Id;

    public TimeOnly ShiftStart { get; init; } = new(DefaultShiftStartHour, default);

    public int GraceMinutes { get; init; } = DefaultGraceMinutes;
}

/// <summary>Converts UTC timestamps to the company's local working day and applies the shift rule.</summary>
internal sealed class WorkSchedule : IWorkSchedule
{
    private readonly TimeZoneInfo _timeZone;

    public WorkSchedule(IOptions<WorkScheduleOptions> options)
    {
        var settings = options.Value;
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone);
        Policy = new AttendancePolicy(settings.ShiftStart, settings.GraceMinutes);
    }

    public AttendancePolicy Policy { get; }

    public DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(ToLocal(utc));

    public TimeOnly LocalTime(DateTime utc) => TimeOnly.FromDateTime(ToLocal(utc));

    private DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _timeZone);
}
