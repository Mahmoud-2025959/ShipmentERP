using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Application.Procurement;

public sealed record GetPurchaseOrderQuery(Guid Id) : IRequest<PurchaseOrderDto>;

internal sealed class GetPurchaseOrderHandler : IRequestHandler<GetPurchaseOrderQuery, PurchaseOrderDto>
{
    private readonly IApplicationDbContext _db;

    public GetPurchaseOrderHandler(IApplicationDbContext db) => _db = db;

    public async Task<PurchaseOrderDto> Handle(GetPurchaseOrderQuery request, CancellationToken ct) =>
        await _db.ProjectPurchaseOrders(_db.PurchaseOrders.AsNoTracking().Where(o => o.Id == request.Id)).FirstOrDefaultAsync(ct)
        ?? throw NotFoundException.For<PurchaseOrder>(request.Id);
}
