using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Notifications;

namespace ShipmentERP.API.Controllers;

/// <summary>Notification log (e-mails sent or waiting); filter by customer for the customer communication history.</summary>
public sealed class NotificationsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.AuditRead)]
    public Task<PagedResult<NotificationDto>> List([FromQuery] GetNotificationsQuery query, CancellationToken ct) => Sender.Send(query, ct);
}
