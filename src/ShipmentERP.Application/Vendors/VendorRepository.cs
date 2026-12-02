using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Vendors;

/// <summary>Loads the vendor aggregate for changes, and saves it.</summary>
public interface IVendorRepository
{
    Task<Vendor> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

internal sealed class VendorRepository : IVendorRepository
{
    private readonly IApplicationDbContext _db;

    public VendorRepository(IApplicationDbContext db) => _db = db;

    public async Task<Vendor> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.Vendors.FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
        ?? throw NotFoundException.For<Vendor>(id);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => _db.SaveChangesAsync(cancellationToken);
}
