using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.Sales;

public sealed record QuotationLineDto(Guid Id, ChargeType ChargeType, string Description, decimal Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record QuotationListItemDto(
    Guid Id, string Number, Guid CustomerId, string CustomerName, string ShipmentRequestNumber,
    string Currency, decimal Total, QuotationStatus Status, DateOnly ValidUntil, DateTime CreatedAtUtc);

public sealed record QuotationDetailsDto(
    Guid Id, string Number, Guid ShipmentRequestId, string ShipmentRequestNumber, Guid CustomerId, string CustomerName,
    string Currency, DateOnly ValidUntil, decimal TaxRate, decimal Subtotal, decimal TaxAmount, decimal Total,
    QuotationStatus Status, string? RejectionReason, Guid? SalesOrderId,
    Guid? PendingApprovalId, string? PendingApprovalRole,
    IReadOnlyList<QuotationLineDto> Lines);

public sealed record GetQuotationsQuery(Guid? CustomerId, QuotationStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<QuotationListItemDto>>;

public sealed record GetQuotationQuery(Guid Id) : IRequest<QuotationDetailsDto>;

internal sealed class QuotationQueryHandlers :
    IRequestHandler<GetQuotationsQuery, PagedResult<QuotationListItemDto>>,
    IRequestHandler<GetQuotationQuery, QuotationDetailsDto>
{
    private readonly IApplicationDbContext _db;

    public QuotationQueryHandlers(IApplicationDbContext db) => _db = db;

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

    public async Task<QuotationDetailsDto> Handle(GetQuotationQuery request, CancellationToken ct)
    {
        var q = await _db.Quotations.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new NotFoundException("Quotation", request.Id);

        var customerName = await _db.Customers.Where(c => c.Id == q.CustomerId).Select(c => c.Name).FirstAsync(ct);
        var requestNumber = await _db.ShipmentRequests.Where(r => r.Id == q.ShipmentRequestId).Select(r => r.Number).FirstAsync(ct);
        var pending = await _db.ApprovalRequests.AsNoTracking()
            .Where(a => a.DocumentType == ApprovableDocumentType.Quotation && a.DocumentId == q.Id && a.Status == ApprovalStatus.Pending)
            .Select(a => new { a.Id, a.RequiredRole })
            .FirstOrDefaultAsync(ct);

        return new QuotationDetailsDto(
            q.Id, q.Number, q.ShipmentRequestId, requestNumber, q.CustomerId, customerName, q.Currency, q.ValidUntil, q.TaxRate,
            q.Subtotal, q.TaxAmount, q.Total, q.Status, q.RejectionReason, q.SalesOrderId, pending?.Id, pending?.RequiredRole,
            q.Lines.Select(l => new QuotationLineDto(l.Id, l.ChargeType, l.Description, l.Quantity, l.UnitPrice, l.LineTotal)).ToList());
    }
}
