using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Warehousing;

namespace ShipmentERP.API.Controllers;

[Route(ApiRoutes.InventoryItems)]
public sealed partial class InventoryItemsController : ApiControllerBase
{
    /// <summary>Damaged or missing goods.</summary>
    [HttpPost(ApiRoutes.Losses)]
    [Authorize(Policy = Permissions.WarehouseWrite)]
    public Task ReportLoss(Guid id, LossRequest body, CancellationToken ct) =>
        Sender.Send(new ReportGoodsLossCommand(id, body.Type, body.Quantity, body.Reason), ct);
}
