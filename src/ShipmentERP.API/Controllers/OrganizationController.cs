using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Administration;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Organization;

namespace ShipmentERP.API.Controllers;

[Route("api")]
public sealed class OrganizationController : ApiControllerBase
{
    [HttpGet("departments")]
    public Task<IReadOnlyList<DepartmentDto>> Departments(CancellationToken ct) => Sender.Send(new GetDepartmentsQuery(), ct);

    [HttpGet("employees")]
    [Authorize(Policy = Permissions.HrRead)]
    public Task<IReadOnlyList<EmployeeDto>> Employees([FromQuery] GetEmployeesQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet("drivers")]
    [Authorize(Policy = Permissions.ShipmentsRead)]
    public Task<IReadOnlyList<DriverDto>> Drivers([FromQuery] GetDriversQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet("audit-logs")]
    [Authorize(Policy = Permissions.AuditRead)]
    public Task<PagedResult<AuditLogDto>> AuditLogs([FromQuery] GetAuditLogsQuery query, CancellationToken ct) => Sender.Send(query, ct);
}
