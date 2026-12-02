using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Application.Procurement;

public sealed record GetPurchaseRequestQuery(Guid Id) : IRequest<PurchaseRequestDetailsDto>;

internal sealed class GetPurchaseRequestHandler : IRequestHandler<GetPurchaseRequestQuery, PurchaseRequestDetailsDto>
{
    private readonly IApplicationDbContext _db;

    public GetPurchaseRequestHandler(IApplicationDbContext db) => _db = db;

    public async Task<PurchaseRequestDetailsDto> Handle(GetPurchaseRequestQuery request, CancellationToken ct)
    {
        var r = await _db.PurchaseRequests.AsNoTracking().Include(x => x.Quotations).FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw NotFoundException.For<PurchaseRequest>(request.Id);

        var shipmentNumber = await _db.Shipments.Where(s => s.Id == r.ShipmentId).Select(s => s.Number).FirstAsync(ct);

        var vendorIds = r.Quotations.Select(q => q.VendorId).Distinct().ToList();
        var vendorNames = await _db.Vendors.Where(v => vendorIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Name, ct);

        var activeOrder = await _db.PurchaseOrders.AsNoTracking()
            .Where(o => o.PurchaseRequestId == r.Id && PurchaseOrder.ActiveStatuses.Contains(o.Status))
            .Select(o => new { o.Id, o.Number })
            .FirstOrDefaultAsync(ct);

        var quotations = r.Quotations
            .OrderBy(q => q.Amount)
            .Select(q => new VendorQuotationDto(
                q.Id, q.VendorId, vendorNames.TryGetValue(q.VendorId, out var name) ? name : DisplayText.Unknown,
                q.Amount, q.Currency, q.TransitDays, q.ValidUntil, q.Notes, q.IsSelected))
            .ToList();

        return new PurchaseRequestDetailsDto(
            r.Id, r.Number, r.ShipmentId, shipmentNumber, r.Reason, r.Status, r.CancellationReason, r.CreatedAtUtc,
            quotations, activeOrder?.Id, activeOrder?.Number);
    }
}
