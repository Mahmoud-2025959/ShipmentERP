using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Customers;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Customers;
using ShipmentERP.Domain.ValueObjects;
using ShipmentERP.Application.Common.Validation;

namespace ShipmentERP.Application.Sales;

public sealed record GetShipmentRequestsQuery(Guid? CustomerId, ShipmentRequestStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<ShipmentRequestDto>>;

internal sealed class GetShipmentRequestsHandler : IRequestHandler<GetShipmentRequestsQuery, PagedResult<ShipmentRequestDto>>
{
    private readonly IApplicationDbContext _db;

    public GetShipmentRequestsHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<ShipmentRequestDto>> Handle(GetShipmentRequestsQuery request, CancellationToken ct)
    {
        var requests = _db.ShipmentRequests.AsNoTracking();
        if (request.CustomerId.HasValue) requests = requests.Where(r => r.CustomerId == request.CustomerId);
        if (request.Status.HasValue) requests = requests.Where(r => r.Status == request.Status);

        return (from r in requests
                join c in _db.Customers on r.CustomerId equals c.Id
                orderby r.CreatedAtUtc descending
                select new ShipmentRequestDto(
                    r.Id, r.Number, r.CustomerId, c.Name,
                    new AddressDto(r.Origin.Line1, r.Origin.City, r.Origin.Country, r.Origin.PostalCode),
                    new AddressDto(r.Destination.Line1, r.Destination.City, r.Destination.Country, r.Destination.PostalCode),
                    new CargoDto(r.Cargo.Description, r.Cargo.WeightKg, r.Cargo.VolumeCbm, r.Cargo.Pieces),
                    r.RequestedPickupDate, r.Notes, r.Status, r.CreatedAtUtc))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
