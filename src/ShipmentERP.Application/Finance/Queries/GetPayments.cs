using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Finance;

public sealed record GetPaymentsQuery(PaymentDirection? Direction, DateOnly? From, DateOnly? To, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<PaymentDto>>;

internal sealed class GetPaymentsHandler : IRequestHandler<GetPaymentsQuery, PagedResult<PaymentDto>>
{
    private readonly IApplicationDbContext _db;

    public GetPaymentsHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<PaymentDto>> Handle(GetPaymentsQuery request, CancellationToken ct)
    {
        var payments = _db.Payments.AsNoTracking();
        if (request.Direction.HasValue) payments = payments.Where(p => p.Direction == request.Direction);
        if (request.From.HasValue) payments = payments.Where(p => p.PaidOn >= request.From);
        if (request.To.HasValue) payments = payments.Where(p => p.PaidOn <= request.To);

        return payments
            .OrderByDescending(p => p.PaidOn).ThenByDescending(p => p.Number)
            .Select(p => new PaymentDto(
                p.Id, p.Number, p.Direction, p.CustomerInvoiceId, p.VendorInvoiceId, p.Amount, p.Currency, p.Method, p.PaidOn, p.Reference))
            .ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
