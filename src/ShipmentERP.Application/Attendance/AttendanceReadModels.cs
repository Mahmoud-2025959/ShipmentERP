using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Attendance;

public sealed record AttendanceRecordDto(
    Guid Id, Guid EmployeeId, string EmployeeName, string DepartmentName, DateOnly WorkDate, AttendanceStatus Status,
    DateTime? CheckInUtc, DateTime? CheckOutUtc, decimal WorkedHours, string? Note);

public sealed record EmployeeAttendanceDto(
    Guid EmployeeId, string EmployeeName, string DepartmentName, int Present, int Late, int Absent, int OnLeave, decimal WorkedHours,
    decimal AttendanceRate);

public sealed record AttendanceOverviewDto(DateOnly From, DateOnly To, IReadOnlyList<EmployeeAttendanceDto> Employees);
