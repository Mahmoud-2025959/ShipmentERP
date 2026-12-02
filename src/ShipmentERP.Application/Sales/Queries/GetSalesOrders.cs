using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Application.Sales;

public sealed record GetSalesOrdersQuery(Guid? CustomerId, SalesOrderStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<SalesOrderDto>>;

internal sealed class GetSalesOrdersHandler : IRequestHandler<GetSalesOrdersQuery, PagedResult<SalesOrderDto>>
{
    private readonly IApplicationDbContext _db;

    public GetSalesOrdersHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<SalesOrderDto>> Handle(GetSalesOrdersQuery request, CancellationToken ct)
    {
        var orders = _db.SalesOrders.AsNoTracking();
        if (request.CustomerId.HasValue) orders = orders.Where(o => o.CustomerId == request.CustomerId);
        if (request.Status.HasValue) orders = orders.Where(o => o.Status == request.Status);

        return _db.ProjectSalesOrders(orders).ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
