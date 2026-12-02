using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Sales;

namespace ShipmentERP.Application.Sales;

/// <summary>
/// Converts an approved quotation into a sales order. Idempotent: calling it again for an already
/// converted quotation returns the existing order (the outbox may deliver the trigger event twice).
/// </summary>
public sealed record ConvertQuotationToSalesOrderCommand(Guid QuotationId) : IRequest<CreatedResponse>;

internal sealed class ConvertQuotationToSalesOrderHandler : IRequestHandler<ConvertQuotationToSalesOrderCommand, CreatedResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;

    public ConvertQuotationToSalesOrderHandler(IApplicationDbContext db, IDocumentNumberGenerator numbers)
    {
        _db = db;
        _numbers = numbers;
    }

    public async Task<CreatedResponse> Handle(ConvertQuotationToSalesOrderCommand request, CancellationToken ct)
    {
        var quotation = await _db.Quotations.FirstOrDefaultAsync(q => q.Id == request.QuotationId, ct)
            ?? throw NotFoundException.For<Quotation>(request.QuotationId);

        // Idempotent: the approval event can be delivered more than once.
        if (quotation.Status == QuotationStatus.ConvertedToOrder)
        {
            var existing = await _db.SalesOrders.AsNoTracking().FirstAsync(o => o.QuotationId == quotation.Id, ct);
            return new CreatedResponse(existing.Id, existing.Number);
        }

        var shipmentRequest = await _db.ShipmentRequests.FirstAsync(r => r.Id == quotation.ShipmentRequestId, ct);
        var number = await _numbers.NextAsync(DocumentSequence.SalesOrder, ct);

        var order = SalesOrder.CreateFromQuotation(quotation, shipmentRequest, number);
        _db.SalesOrders.Add(order);
        await _db.SaveChangesAsync(ct);
        return new CreatedResponse(order.Id, order.Number);
    }
}
