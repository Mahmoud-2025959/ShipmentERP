using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Customers;

namespace ShipmentERP.Application.Customers;

public sealed record GetCustomersQuery(string? Search, bool? IsActive, int Page = 1, int PageSize = 20) : IRequest<PagedResult<CustomerListItemDto>>;

internal sealed class GetCustomersHandler : IRequestHandler<GetCustomersQuery, PagedResult<CustomerListItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetCustomersHandler(IApplicationDbContext db) => _db = db;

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
}
