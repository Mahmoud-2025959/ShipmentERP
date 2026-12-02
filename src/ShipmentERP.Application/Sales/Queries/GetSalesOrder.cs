using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Application.Sales;

public sealed record GetSalesOrderQuery(Guid Id) : IRequest<SalesOrderDto>;

internal sealed class GetSalesOrderHandler : IRequestHandler<GetSalesOrderQuery, SalesOrderDto>
{
    private readonly IApplicationDbContext _db;

    public GetSalesOrderHandler(IApplicationDbContext db) => _db = db;

    public async Task<SalesOrderDto> Handle(GetSalesOrderQuery request, CancellationToken ct) =>
        await _db.ProjectSalesOrders(_db.SalesOrders.AsNoTracking().Where(o => o.Id == request.Id)).FirstOrDefaultAsync(ct)
        ?? throw NotFoundException.For<SalesOrder>(request.Id);
}
