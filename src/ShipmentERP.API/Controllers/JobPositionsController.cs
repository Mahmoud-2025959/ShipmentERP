using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Organization;

namespace ShipmentERP.API.Controllers;

[Route(ApiRoutes.JobPositions)]
public sealed class JobPositionsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.HrRead)]
    public Task<IReadOnlyList<JobPositionDto>> List([FromQuery] GetJobPositionsQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpPost]
    [Authorize(Policy = Permissions.HrWrite)]
    public Task<Guid> Create(CreateJobPositionCommand command, CancellationToken ct) => Sender.Send(command, ct);
}
