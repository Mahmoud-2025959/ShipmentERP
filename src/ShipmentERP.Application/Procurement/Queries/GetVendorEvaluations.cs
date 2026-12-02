using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;

namespace ShipmentERP.Application.Procurement;

public sealed record VendorEvaluationDto(
    Guid Id, Guid VendorId, string VendorName, Guid? PurchaseOrderId, string? PurchaseOrderNumber, DateOnly EvaluatedOn,
    int OnTimeScore, int QualityScore, int CommunicationScore, decimal OverallScore, string? Comment);

public sealed record GetVendorEvaluationsQuery(Guid? VendorId, DateOnly? From, DateOnly? To, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<VendorEvaluationDto>>;

internal sealed class GetVendorEvaluationsHandler : IRequestHandler<GetVendorEvaluationsQuery, PagedResult<VendorEvaluationDto>>
{
    private readonly IApplicationDbContext _db;

    public GetVendorEvaluationsHandler(IApplicationDbContext db) => _db = db;

    public async Task<PagedResult<VendorEvaluationDto>> Handle(GetVendorEvaluationsQuery request, CancellationToken ct)
    {
        var evaluations = _db.VendorEvaluations.AsNoTracking();
        if (request.VendorId.HasValue) evaluations = evaluations.Where(e => e.VendorId == request.VendorId);
        if (request.From.HasValue) evaluations = evaluations.Where(e => e.EvaluatedOn >= request.From);
        if (request.To.HasValue) evaluations = evaluations.Where(e => e.EvaluatedOn <= request.To);

        var page =
            from e in evaluations
            join v in _db.Vendors on e.VendorId equals v.Id
            join o in _db.PurchaseOrders on e.PurchaseOrderId equals (Guid?)o.Id into orders
            from o in orders.DefaultIfEmpty()
            orderby e.EvaluatedOn descending
            select new { e, VendorName = v.Name, OrderNumber = o == null ? null : o.Number };

        var result = await page.ToPagedResultAsync(request.Page, request.PageSize, ct);

        // The overall score is computed by the domain entity, not re-implemented in SQL.
        return new PagedResult<VendorEvaluationDto>(
            result.Items.Select(r => new VendorEvaluationDto(
                r.e.Id, r.e.VendorId, r.VendorName, r.e.PurchaseOrderId, r.OrderNumber, r.e.EvaluatedOn,
                r.e.OnTimeScore, r.e.QualityScore, r.e.CommunicationScore, r.e.OverallScore, r.e.Comment)).ToList(),
            result.Page, result.PageSize, result.TotalCount);
    }
}
