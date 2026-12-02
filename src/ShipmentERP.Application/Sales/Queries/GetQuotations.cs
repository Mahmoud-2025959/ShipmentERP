using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Application.Sales;

public sealed record GetQuotationsQuery(Guid? CustomerId, QuotationStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<QuotationListItemDto>>;

internal sealed class GetQuotationsHandler : IRequestHandler<GetQuotationsQuery, PagedResult<QuotationListItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetQuotationsHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<QuotationListItemDto>> Handle(GetQuotationsQuery request, CancellationToken ct)
    {
        var quotations = _db.Quotations.AsNoTracking();
        if (request.CustomerId.HasValue) quotations = quotations.Where(q => q.CustomerId == request.CustomerId);
        if (request.Status.HasValue) quotations = quotations.Where(q => q.Status == request.Status);

        return (from q in quotations
                join c in _db.Customers on q.CustomerId equals c.Id
                join r in _db.ShipmentRequests on q.ShipmentRequestId equals r.Id
                orderby q.CreatedAtUtc descending
                select new QuotationListItemDto(q.Id, q.Number, q.CustomerId, c.Name, r.Number, q.Currency, q.Total, q.Status, q.ValidUntil, q.CreatedAtUtc))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
