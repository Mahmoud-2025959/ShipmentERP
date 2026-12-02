using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Customers;

namespace ShipmentERP.Application.Customers;

/// <summary>Loads the customer aggregate (with its contacts) for changes, and saves it.</summary>
public interface ICustomerRepository
{
    Task<Customer> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

internal sealed class CustomerRepository : ICustomerRepository
{
    private readonly IApplicationDbContext _db;

    public CustomerRepository(IApplicationDbContext db) => _db = db;

    public async Task<Customer> GetForUpdateAsync(Guid id, CancellationToken cancellationToken) =>
        await _db.Customers.Include(c => c.Contacts).FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
        ?? throw NotFoundException.For<Customer>(id);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => _db.SaveChangesAsync(cancellationToken);
}
