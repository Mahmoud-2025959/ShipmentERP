using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Organization;

namespace ShipmentERP.API.Controllers;

/// <summary>HR: hiring, transfers, leave and termination. The employee list is served by the organization endpoints.</summary>
[Route(ApiRoutes.EmployeesResource)]
public sealed partial class EmployeesController : ApiControllerBase
{
    [HttpGet(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.HrRead)]
    public Task<EmployeeDetailsDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetEmployeeQuery(id), ct);

    [HttpPost]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task<Guid> Hire(HireEmployeeCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPost(ApiRoutes.Transfer)]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task Transfer(Guid id, TransferRequest body, CancellationToken ct) =>
        Sender.Send(new TransferEmployeeCommand(id, body.DepartmentId, body.JobPositionId), ct);

    /// <summary>Leave (OnLeave), return (Active) or termination (Terminated).</summary>
    [HttpPost(ApiRoutes.EmploymentStatus)]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task ChangeStatus(Guid id, EmploymentStatusRequest body, CancellationToken ct) =>
        Sender.Send(new ChangeEmploymentStatusCommand(id, body.Status), ct);
}
