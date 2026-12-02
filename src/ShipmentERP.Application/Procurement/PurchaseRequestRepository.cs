using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Application.Procurement;

/// <summary>Loads the purchase request aggregate (with its vendor quotations) for changes, and saves it.</summary>
public interface IPurchaseRequestRepository
{
    Task<PurchaseRequest> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

internal sealed class PurchaseRequestRepository : IPurchaseRequestRepository
{
    private readonly IApplicationDbContext _db;

    public PurchaseRequestRepository(IApplicationDbContext db) => _db = db;

    public async Task<PurchaseRequest> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.PurchaseRequests.Include(r => r.Quotations).FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
        ?? throw NotFoundException.For<PurchaseRequest>(id);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => _db.SaveChangesAsync(cancellationToken);
}
