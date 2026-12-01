using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Customers;

public sealed record CustomerListItemDto(Guid Id, string Code, string Name, string Email, string? Phone, string City, bool IsActive);

public sealed record CustomerContactDto(Guid Id, string FullName, string Email, string? Phone, string? JobTitle, bool IsPrimary);

public sealed record CustomerActivityDto(int ShipmentRequests, int Quotations, int SalesOrders, int Shipments, int DeliveredShipments);

public sealed record CustomerDetailsDto(
    Guid Id, string Code, string Name, string Email, string? Phone, string? TaxNumber, AddressDto BillingAddress,
    decimal CreditLimit, int PaymentTermsDays, bool IsActive, DateTime CreatedAtUtc,
    IReadOnlyList<CustomerContactDto> Contacts, CustomerActivityDto Activity);

public sealed record GetCustomersQuery(string? Search, bool? IsActive, int Page = 1, int PageSize = 20) : IRequest<PagedResult<CustomerListItemDto>>;

public sealed record GetCustomerQuery(Guid Id) : IRequest<CustomerDetailsDto>;

internal sealed class CustomerQueryHandlers :
    IRequestHandler<GetCustomersQuery, PagedResult<CustomerListItemDto>>,
    IRequestHandler<GetCustomerQuery, CustomerDetailsDto>
{
    private readonly IApplicationDbContext _db;

    public CustomerQueryHandlers(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<CustomerListItemDto>> Handle(GetCustomersQuery request, CancellationToken ct)
    {
        var query = _db.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(c => c.Name.Contains(term) || c.Code.Contains(term) || c.Email.Contains(term));
        }
        if (request.IsActive.HasValue)
            query = query.Where(c => c.IsActive == request.IsActive.Value);

        return query
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemDto(c.Id, c.Code, c.Name, c.Email, c.Phone, c.BillingAddress.City, c.IsActive))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }

    public async Task<CustomerDetailsDto> Handle(GetCustomerQuery request, CancellationToken ct)
    {
        var c = await _db.Customers.AsNoTracking().Include(x => x.Contacts).FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException("Customer", request.Id);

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
