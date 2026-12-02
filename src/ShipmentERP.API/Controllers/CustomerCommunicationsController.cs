using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Customers;

namespace ShipmentERP.API.Controllers;

/// <summary>Sales &amp; CRM communication history: logged interactions plus notifications the system sent.</summary>
[Route(ApiRoutes.Root)]
public sealed class CustomerCommunicationsController : ApiControllerBase
{
    [HttpPost(ApiRoutes.CustomerInteractions)]
    [Authorize(Policy = Permissions.CustomersWrite)]
    public Task<Guid> Log(LogCustomerInteractionCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpGet(ApiRoutes.CustomerCommunicationHistory)]
    [Authorize(Policy = Permissions.CustomersRead)]
    public Task<IReadOnlyList<CommunicationEntryDto>> History(Guid id, [FromQuery] int take = 50, CancellationToken ct = default) =>
        Sender.Send(new GetCustomerCommunicationHistoryQuery(id, take), ct);
}
