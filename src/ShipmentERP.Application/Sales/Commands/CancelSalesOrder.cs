using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Application.Sales;

public sealed record CancelSalesOrderCommand(Guid SalesOrderId, string Reason) : IRequest;

internal sealed class CancelSalesOrderHandler : IRequestHandler<CancelSalesOrderCommand>
{
    private readonly IApplicationDbContext _db;

    public CancelSalesOrderHandler(IApplicationDbContext db) => _db = db;

    public async Task Handle(CancelSalesOrderCommand request, CancellationToken ct)
    {
        var order = await _db.SalesOrders.FirstOrDefaultAsync(o => o.Id == request.SalesOrderId, ct)
            ?? throw NotFoundException.For<SalesOrder>(request.SalesOrderId);
        order.Cancel(request.Reason);
        await _db.SaveChangesAsync(ct);
    }
}
