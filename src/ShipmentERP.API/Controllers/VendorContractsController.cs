using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.API.Events;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Application.Vendors;

namespace ShipmentERP.API.Controllers;

/// <summary>Vendor contracts and agreed service rates. Procurement prices carrier quotations from the effective contract first.</summary>
[Route(ApiRoutes.VendorContracts)]
public sealed class VendorContractsController : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.VendorsRead)]
    public Task<IReadOnlyList<VendorContractDto>> List([FromQuery] GetVendorContractsQuery query, CancellationToken ct) => Sender.Send(query, ct);

    [HttpGet(ApiRoutes.Id)]
    [Authorize(Policy = Permissions.VendorsRead)]
    public Task<VendorContractDto> Get(Guid id, CancellationToken ct) => Sender.Send(new GetVendorContractQuery(id), ct);

    [HttpPost]
    [Authorize(Policy = Permissions.VendorsWrite)]
    public Task<Guid> Sign(SignVendorContractCommand command, CancellationToken ct) => Sender.Send(command, ct);

    [HttpPost(ApiRoutes.Rates)]
    [Authorize(Policy = Permissions.VendorsWrite)]
    public Task<Guid> AddRate(Guid id, VendorServiceRateInput body, CancellationToken ct) =>
        Sender.Send(new AddVendorServiceRateCommand(id, body), ct);

    [HttpPost(ApiRoutes.Terminate)]
    [Authorize(Policy = Permissions.VendorsWrite)]
    public Task Terminate(Guid id, ReasonRequest body, CancellationToken ct) =>
        Sender.Send(new TerminateVendorContractCommand(id, body.Reason), ct);
}
