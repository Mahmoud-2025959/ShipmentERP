using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Finance;

namespace ShipmentERP.Application.Finance;

/// <summary>Loads a customer invoice for changes, and saves it.</summary>
public interface ICustomerInvoiceRepository
{
    Task<CustomerInvoice> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Loads a vendor invoice for changes, and saves it.</summary>
public interface IVendorInvoiceRepository
{
    Task<VendorInvoice> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

internal sealed class CustomerInvoiceRepository : ICustomerInvoiceRepository
{
    private readonly IApplicationDbContext _db;

    public CustomerInvoiceRepository(IApplicationDbContext db) => _db = db;

    public async Task<CustomerInvoice> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.CustomerInvoices.FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
        ?? throw NotFoundException.For<CustomerInvoice>(id);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => _db.SaveChangesAsync(cancellationToken);
}

internal sealed class VendorInvoiceRepository : IVendorInvoiceRepository
{
    private readonly IApplicationDbContext _db;

    public VendorInvoiceRepository(IApplicationDbContext db) => _db = db;

    public async Task<VendorInvoice> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.VendorInvoices.FirstOrDefaultAsync(i => i.Id == id, cancellationToken)
        ?? throw NotFoundException.For<VendorInvoice>(id);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => _db.SaveChangesAsync(cancellationToken);
}
