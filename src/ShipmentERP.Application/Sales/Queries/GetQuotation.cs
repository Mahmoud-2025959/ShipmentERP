using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Application.Sales;

public sealed record GetQuotationQuery(Guid Id) : IRequest<QuotationDetailsDto>;

internal sealed class GetQuotationHandler : IRequestHandler<GetQuotationQuery, QuotationDetailsDto>
{
    private readonly IApplicationDbContext _db;

    public GetQuotationHandler(IApplicationDbContext db) => _db = db;

    public async Task<QuotationDetailsDto> Handle(GetQuotationQuery request, CancellationToken ct)
    {
        var q = await _db.Quotations.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw NotFoundException.For<Quotation>(request.Id);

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
