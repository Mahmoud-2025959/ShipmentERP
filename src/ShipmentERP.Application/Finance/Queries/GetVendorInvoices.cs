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

public sealed record GetVendorInvoicesQuery(Guid? VendorId, VendorInvoiceStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<VendorInvoiceDto>>;

internal sealed class GetVendorInvoicesHandler : IRequestHandler<GetVendorInvoicesQuery, PagedResult<VendorInvoiceDto>>
{
    private readonly IApplicationDbContext _db;

    public GetVendorInvoicesHandler(IApplicationDbContext db) => _db = db;

    public Task<PagedResult<VendorInvoiceDto>> Handle(GetVendorInvoicesQuery request, CancellationToken ct)
    {
        var invoices = _db.VendorInvoices.AsNoTracking();
        if (request.VendorId.HasValue) invoices = invoices.Where(i => i.VendorId == request.VendorId);
        if (request.Status.HasValue) invoices = invoices.Where(i => i.Status == request.Status);

        return _db.ProjectVendorInvoices(invoices).ToPagedResultAsync(request.Page, request.PageSize, ct);
    }
}
