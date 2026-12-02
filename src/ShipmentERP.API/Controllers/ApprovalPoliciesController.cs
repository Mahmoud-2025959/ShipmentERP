using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common.Security;

namespace ShipmentERP.API.Controllers;

/// <summary>Administration: approval rules are data (role, department, amount range per document type), changed without deployment.</summary>
[Route(ApiRoutes.ApprovalPolicies)]
public sealed partial class ApprovalPoliciesController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.ApprovalsRead)]
    public Task<IReadOnlyList<ApprovalPolicyDto>> List([FromQuery] GetApprovalPoliciesQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpPost]
    [Authorize(Policy = Permissions.ApprovalPoliciesManage)]
    public Task<Guid> Create(CreateApprovalPolicyCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPut(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.ApprovalPoliciesManage)]
    public Task Update(Guid id, UpdateApprovalPolicyRequest body, CancellationToken ct) =>
        Sender.Send(new UpdateApprovalPolicyCommand(
            id, body.Name, body.MinAmount, body.MaxAmount, body.RequiredRole, body.ApproverDepartmentId, body.IsActive), ct);
}
