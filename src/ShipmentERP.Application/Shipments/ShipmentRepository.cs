using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Shipments;

/// <summary>Loads the shipment aggregate with everything its domain methods need, and saves it.</summary>
public interface IShipmentRepository
{
    Task<Shipment> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

internal sealed class ShipmentRepository : IShipmentRepository
{
    private readonly IApplicationDbContext _db;

    public ShipmentRepository(IApplicationDbContext db) => _db = db;

    public async Task<Shipment> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.Shipments
            .Include(s => s.Assignments)
            .Include(s => s.TrackingEvents)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
        ?? throw NotFoundException.For<Shipment>(id);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => _db.SaveChangesAsync(cancellationToken);
}
