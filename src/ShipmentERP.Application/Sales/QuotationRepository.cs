using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Application.Sales;

/// <summary>Loads the quotation aggregate (with its lines) for changes, and saves it.</summary>
public interface IQuotationRepository
{
    Task<Quotation> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

internal sealed class QuotationRepository : IQuotationRepository
{
    private readonly IApplicationDbContext _db;

    public QuotationRepository(IApplicationDbContext db) => _db = db;

    public async Task<Quotation> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.Quotations.Include(q => q.Lines).FirstOrDefaultAsync(q => q.Id == id, cancellationToken)
        ?? throw NotFoundException.For<Quotation>(id);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => _db.SaveChangesAsync(cancellationToken);
}
