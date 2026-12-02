using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Administration;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Organization;

namespace ShipmentERP.API.Controllers;

[Route(ApiRoutes.Root)]
public sealed class OrganizationController : ApiControllerBase
{
    [HttpGet(ApiRoutes.Departments)]
    public Task<IReadOnlyList<DepartmentDto>> Departments(CancellationToken ct) => Sender.Send(new GetDepartmentsQuery(), ct);

    [HttpGet(ApiRoutes.Employees)]
    [Authorize(Policy = Permissions.HrRead)]
    public Task<IReadOnlyList<EmployeeDto>> Employees([FromQuery] GetEmployeesQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet(ApiRoutes.Drivers)]
    [Authorize(Policy = Permissions.ShipmentsRead)]
    public Task<IReadOnlyList<DriverDto>> Drivers([FromQuery] GetDriversQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet(ApiRoutes.AuditLogs)]
    [Authorize(Policy = Permissions.AuditRead)]
    public Task<PagedResult<AuditLogDto>> AuditLogs([FromQuery] GetAuditLogsQuery query, CancellationToken ct) => Sender.Send(query, ct);
}
