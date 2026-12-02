using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Warehousing;

namespace ShipmentERP.API.Controllers;

/// <summary>Warehouse &amp; Inventory: storage locations, incoming goods, dispatch to shipments, utilisation.</summary>
public sealed partial class WarehousesController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.WarehouseRead)]
    public Task<IReadOnlyList<WarehouseDto>> List([FromQuery] GetWarehousesQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpPost]
    [Authorize(Policy = Permissions.WarehouseWrite)]
    public Task<Guid> Create(CreateWarehouseCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPost(ApiRoutes.Activate)]
    [Authorize(Policy = Permissions.WarehouseWrite)]
    public Task Activate(Guid id, CancellationToken ct) => Sender.Send(new ChangeWarehouseStatusCommand(id, IsActive: true), ct);

    [HttpPost(ApiRoutes.Deactivate)]
    [Authorize(Policy = Permissions.WarehouseWrite)]
    public Task Deactivate(Guid id, CancellationToken ct) => Sender.Send(new ChangeWarehouseStatusCommand(id, IsActive: false), ct);

    /// <summary>Step 5: stock of a customer in this warehouse and free capacity.</summary>
    [HttpGet(ApiRoutes.Availability)]
    [Authorize(Policy = Permissions.WarehouseRead)]
    public Task<WarehouseAvailabilityDto> Availability(Guid id, [FromQuery] Guid? customerId, [FromQuery] bool inStockOnly = true,
        CancellationToken ct = default) =>
        Sender.Send(new GetWarehouseAvailabilityQuery(id, customerId, inStockOnly), ct);

    /// <summary>Incoming goods.</summary>
    [HttpPost(ApiRoutes.Receipts)]
    [Authorize(Policy = Permissions.WarehouseWrite)]
    public Task<Guid> Receive(Guid id, ReceiptRequest body, CancellationToken ct) =>
        Sender.Send(new ReceiveGoodsCommand(id, body.CustomerId, body.Sku, body.Description, body.VolumePerUnitCbm, body.Quantity, body.Reference), ct);

    /// <summary>Step 10 / ERP-05: outgoing goods for a shipment; the shipment becomes Dispatched.</summary>
    [HttpPost(ApiRoutes.Dispatches)]
    [Authorize(Policy = Permissions.WarehouseWrite)]
    public Task Dispatch(Guid id, DispatchGoodsRequest body, CancellationToken ct) =>
        Sender.Send(new DispatchShipmentGoodsCommand(id, body.ShipmentId, body.Lines, body.Location), ct);
}
