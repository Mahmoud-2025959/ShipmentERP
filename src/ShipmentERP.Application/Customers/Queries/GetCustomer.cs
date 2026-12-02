using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Customers;

namespace ShipmentERP.Application.Customers;

public sealed record GetCustomerQuery(Guid Id) : IRequest<CustomerDetailsDto>;

internal sealed class GetCustomerHandler : IRequestHandler<GetCustomerQuery, CustomerDetailsDto>
{
    private readonly IApplicationDbContext _db;

    public GetCustomerHandler(IApplicationDbContext db) => _db = db;

    public async Task<CustomerDetailsDto> Handle(GetCustomerQuery request, CancellationToken ct)
    {
        var c = await _db.Customers.AsNoTracking().Include(x => x.Contacts).FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw NotFoundException.For<Customer>(request.Id);

        // Cross-module view of the customer: all departments reference the same customer record.
        var activity = new CustomerActivityDto(
            await _db.ShipmentRequests.CountAsync(r => r.CustomerId == c.Id, ct),
            await _db.Quotations.CountAsync(q => q.CustomerId == c.Id, ct),
            await _db.SalesOrders.CountAsync(o => o.CustomerId == c.Id, ct),
            await _db.Shipments.CountAsync(s => s.CustomerId == c.Id, ct),
            await _db.Shipments.CountAsync(s => s.CustomerId == c.Id && s.Status == ShipmentStatus.Delivered, ct));

        return new CustomerDetailsDto(
            c.Id, c.Code, c.Name, c.Email, c.Phone, c.TaxNumber, AddressDto.From(c.BillingAddress), c.CreditLimit, c.PaymentTermsDays,
            c.IsActive, c.CreatedAtUtc,
            c.Contacts.OrderByDescending(x => x.IsPrimary).ThenBy(x => x.FullName)
                .Select(x => new CustomerContactDto(x.Id, x.FullName, x.Email, x.Phone, x.JobTitle, x.IsPrimary)).ToList(),
            activity);
    }
}
