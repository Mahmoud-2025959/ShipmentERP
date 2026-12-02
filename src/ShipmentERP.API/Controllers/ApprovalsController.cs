using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Approvals;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Controllers;

public sealed class ApprovalsController : ApiControllerBase
{
    /// <summary>Approvals waiting for the current user (by role and department).</summary>
    [HttpGet(ApiRoutes.Pending)]
    [Authorize(Policy = Permissions.ApprovalsDecide)]
    public Task<IReadOnlyList<ApprovalRequestDto>> MyPending(CancellationToken ct) => Sender.Send(new GetMyPendingApprovalsQuery(), ct);

    /// <summary>Approval overview for management.</summary>
    [HttpGet]
    [Authorize(Policy = Permissions.ApprovalsRead)]
    public Task<IReadOnlyList<ApprovalRequestDto>> List([FromQuery] GetApprovalRequestsQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.ApprovalsRead)]
    public Task<ApprovalRequestDetailsDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetApprovalRequestQuery(id), ct);

    [HttpPost(ApiRoutes.Approve)]
    [Authorize(Policy = Permissions.ApprovalsDecide)]
    public Task<ApprovalStatus> Approve(Guid id, CommentRequest body, CancellationToken ct) =>
        Sender.Send(new ApproveRequestCommand(id, body.Comment), ct);

    [HttpPost(ApiRoutes.Reject)]
    [Authorize(Policy = Permissions.ApprovalsDecide)]
    public Task<ApprovalStatus> Reject(Guid id, CommentRequest body, CancellationToken ct) =>
        Sender.Send(new RejectRequestCommand(id, body.Comment ?? string.Empty), ct);

    public sealed record CommentRequest(string? Comment);
}
