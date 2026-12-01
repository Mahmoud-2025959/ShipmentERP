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

public sealed record CancelSalesOrderCommand(Guid SalesOrderId, string Reason) : IRequest;

public sealed record SalesOrderDto(
    Guid Id, string Number, Guid QuotationId, string QuotationNumber, Guid CustomerId, string CustomerName,
    AddressDto Origin, AddressDto Destination, CargoDto Cargo, DateOnly RequestedPickupDate,
    string Currency, decimal Subtotal, decimal TaxAmount, decimal Total, SalesOrderStatus Status,
    Guid? ShipmentId, string? ShipmentNumber, DateTime CreatedAtUtc);

public sealed record GetSalesOrdersQuery(Guid? CustomerId, SalesOrderStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<SalesOrderDto>>;

public sealed record GetSalesOrderQuery(Guid Id) : IRequest<SalesOrderDto>;

internal sealed class SalesOrderHandlers :
    IRequestHandler<ConvertQuotationToSalesOrderCommand, CreatedResponse>,
    IRequestHandler<CancelSalesOrderCommand>,
    IRequestHandler<GetSalesOrdersQuery, PagedResult<SalesOrderDto>>,
    IRequestHandler<GetSalesOrderQuery, SalesOrderDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;

    public SalesOrderHandlers(IApplicationDbContext db, IDocumentNumberGenerator numbers)
    {
        _db = db;
        _numbers = numbers;
    }

    public async Task<CreatedResponse> Handle(ConvertQuotationToSalesOrderCommand request, CancellationToken ct)
    {
        var quotation = await _db.Quotations.FirstOrDefaultAsync(q => q.Id == request.QuotationId, ct)
            ?? throw new NotFoundException(nameof(Quotation), request.QuotationId);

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

    public async Task Handle(CancelSalesOrderCommand request, CancellationToken ct)
    {
        var order = await _db.SalesOrders.FirstOrDefaultAsync(o => o.Id == request.SalesOrderId, ct)
            ?? throw new NotFoundException(nameof(SalesOrder), request.SalesOrderId);
        order.Cancel(request.Reason);
        await _db.SaveChangesAsync(ct);
    }

    public Task<PagedResult<SalesOrderDto>> Handle(GetSalesOrdersQuery request, CancellationToken ct)
    {
        var orders = _db.SalesOrders.AsNoTracking();
        if (request.CustomerId.HasValue) orders = orders.Where(o => o.CustomerId == request.CustomerId);
        if (request.Status.HasValue) orders = orders.Where(o => o.Status == request.Status);

        return Project(orders).ToPagedResultAsync(request.Page, request.PageSize, ct);
    }

    public async Task<SalesOrderDto> Handle(GetSalesOrderQuery request, CancellationToken ct) =>
        await Project(_db.SalesOrders.AsNoTracking().Where(o => o.Id == request.Id)).FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException(nameof(SalesOrder), request.Id);

    private IQueryable<SalesOrderDto> Project(IQueryable<SalesOrder> orders) =>
        from o in orders
        join c in _db.Customers on o.CustomerId equals c.Id
        join q in _db.Quotations on o.QuotationId equals q.Id
        join s in _db.Shipments on o.Id equals s.SalesOrderId into shipments
        from s in shipments.DefaultIfEmpty()
        orderby o.CreatedAtUtc descending
        select new SalesOrderDto(
            o.Id, o.Number, o.QuotationId, q.Number, o.CustomerId, c.Name,
            new AddressDto(o.Origin.Line1, o.Origin.City, o.Origin.Country, o.Origin.PostalCode),
            new AddressDto(o.Destination.Line1, o.Destination.City, o.Destination.Country, o.Destination.PostalCode),
            new CargoDto(o.Cargo.Description, o.Cargo.WeightKg, o.Cargo.VolumeCbm, o.Cargo.Pieces),
            o.RequestedPickupDate, o.Currency, o.Subtotal, o.TaxAmount, o.Total, o.Status,
            s != null ? (Guid?)s.Id : null, s != null ? s.Number : null,
            o.CreatedAtUtc);
}
