using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Finance;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Controllers;

/// <summary>Step 16 / ERP-10: profit of a shipment (revenue − carrier cost − expenses).</summary>
[Route(ApiRoutes.Shipments)]
public sealed class ShipmentProfitabilityController : ApiControllerBase
{
    [HttpGet(ApiRoutes.Profitability)]
    [Authorize(Policy = Permissions.FinanceRead)]
    public Task<ShipmentProfitabilityDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetShipmentProfitabilityQuery(id), ct);
}
