using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Shipments;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Controllers;

public sealed class ShipmentsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.ShipmentsRead)]
    public Task<PagedResult<ShipmentListItemDto>> List([FromQuery] GetShipmentsQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.ShipmentsRead)]
    public Task<ShipmentDetailsDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetShipmentQuery(id), ct);

    /// <summary>Step 4: Operations converts a sales order into a shipment.</summary>
    [HttpPost]
    [Authorize(Policy = Permissions.ShipmentsWrite)]
    public async Task<ActionResult<CreatedResponse>> CreateFromOrder(CreateShipmentFromSalesOrderCommand command, CancellationToken ct)
    {
        var result = await Sender.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPost("{id:guid}/require-external-carrier")]
    [Authorize(Policy = Permissions.ShipmentsWrite)]
    public Task RequireExternalCarrier(Guid id, ReasonRequest body, CancellationToken ct) =>
        Sender.Send(new RequireExternalCarrierCommand(id, body.Reason), ct);

    [HttpPost("{id:guid}/assign")]
    [Authorize(Policy = Permissions.ShipmentsWrite)]
    public Task Assign(Guid id, AssignRequest body, CancellationToken ct) =>
        Sender.Send(new AssignShipmentCommand(id, body.CarrierVendorId, body.DriverId, body.VehiclePlate), ct);

    [HttpPost("{id:guid}/dispatch")]
    [Authorize(Policy = Permissions.ShipmentsWrite)]
    public Task Dispatch(Guid id, DispatchRequest body, CancellationToken ct) =>
        Sender.Send(new DispatchShipmentCommand(id, body.WarehouseId, body.Location), ct);

    [HttpPost("{id:guid}/status")]
    [Authorize(Policy = Permissions.ShipmentsWrite)]
    public Task UpdateStatus(Guid id, StatusRequest body, CancellationToken ct) =>
        Sender.Send(new UpdateShipmentStatusCommand(id, body.Status, body.Location, body.Note), ct);

    [HttpPost("{id:guid}/delay")]
    [Authorize(Policy = Permissions.ShipmentsWrite)]
    public Task ReportDelay(Guid id, DelayRequest body, CancellationToken ct) =>
        Sender.Send(new ReportShipmentDelayCommand(id, body.Reason, body.Location, body.NewPlannedDeliveryDate), ct);

    [HttpPost("{id:guid}/deliver")]
    [Authorize(Policy = Permissions.ShipmentsWrite)]
    public Task ConfirmDelivery(Guid id, DeliveryRequest body, CancellationToken ct) =>
        Sender.Send(new ConfirmDeliveryCommand(id, body.ReceivedByName, body.ProofOfDeliveryReference, body.Location), ct);

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = Permissions.ShipmentsWrite)]
    public Task Cancel(Guid id, ReasonRequest body, CancellationToken ct) =>
        Sender.Send(new CancelShipmentCommand(id, body.Reason), ct);

    public sealed record AssignRequest(Guid? CarrierVendorId, Guid DriverId, string? VehiclePlate);
    public sealed record DispatchRequest(Guid WarehouseId, string? Location);
    public sealed record StatusRequest(ShipmentStatus Status, string? Location, string? Note);
    public sealed record DelayRequest(string Reason, string? Location, DateOnly? NewPlannedDeliveryDate);
    public sealed record DeliveryRequest(string ReceivedByName, string? ProofOfDeliveryReference, string? Location);
}
