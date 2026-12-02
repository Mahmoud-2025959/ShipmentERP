using ShipmentERP.Application.Warehousing;

namespace ShipmentERP.API.Controllers;

public sealed partial class WarehousesController
{
    public sealed record DispatchGoodsRequest(Guid ShipmentId, IReadOnlyList<DispatchLine> Lines, string? Location);
}
