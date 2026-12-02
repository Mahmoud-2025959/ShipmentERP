using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Organization;

namespace ShipmentERP.API.Controllers;

/// <summary>HR: departments (the list itself is served by the organization endpoints).</summary>
[Route(ApiRoutes.DepartmentsResource)]
public sealed partial class DepartmentsController : ApiControllerBase
{
    [HttpPost]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task<Guid> Create(CreateDepartmentCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPut(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task Update(Guid id, UpdateDepartmentRequest body, CancellationToken ct) =>
        Sender.Send(new UpdateDepartmentCommand(id, body.Name, body.IsActive), ct);
}
