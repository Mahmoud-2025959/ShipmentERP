using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Attendance;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;

namespace ShipmentERP.API.Controllers;

/// <summary>HR attendance: check-in/out (late arrivals detected from the shift rule), absences and the overview.</summary>
public sealed class AttendanceController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.HrRead)]
    public Task<PagedResult<AttendanceRecordDto>> List([FromQuery] GetAttendanceQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet(ApiRoutes.Overview)]
    [Authorize(Policy = Permissions.HrRead)]
    public Task<AttendanceOverviewDto> Overview([FromQuery] GetAttendanceOverviewQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpPost(ApiRoutes.CheckIn)]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task<Guid> CheckIn(CheckInCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPost(ApiRoutes.CheckOut)]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task CheckOut(CheckOutCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPost(ApiRoutes.Absences)]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task<Guid> RecordAbsence(RecordAbsenceCommand command, CancellationToken ct) => Sender.Send(command, ct);
}
