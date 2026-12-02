using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Application.Procurement;

/// <summary>Loads the purchase order aggregate for changes, and saves it.</summary>
public interface IPurchaseOrderRepository
{
    Task<PurchaseOrder> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

internal sealed class PurchaseOrderRepository : IPurchaseOrderRepository
{
    private readonly IApplicationDbContext _db;

    public PurchaseOrderRepository(IApplicationDbContext db) => _db = db;

    public async Task<PurchaseOrder> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.PurchaseOrders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken)
        ?? throw NotFoundException.For<PurchaseOrder>(id);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => _db.SaveChangesAsync(cancellationToken);
}
