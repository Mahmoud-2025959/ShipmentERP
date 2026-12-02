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

public sealed record GetVendorInvoiceQuery(Guid Id) : IRequest<VendorInvoiceDto>;

internal sealed class GetVendorInvoiceHandler : IRequestHandler<GetVendorInvoiceQuery, VendorInvoiceDto>
{
    private readonly IApplicationDbContext _db;

    public GetVendorInvoiceHandler(IApplicationDbContext db) => _db = db;

    public async Task<VendorInvoiceDto> Handle(GetVendorInvoiceQuery request, CancellationToken ct) =>
        await _db.ProjectVendorInvoices(_db.VendorInvoices.AsNoTracking().Where(i => i.Id == request.Id)).FirstOrDefaultAsync(ct)
        ?? throw NotFoundException.For<VendorInvoice>(request.Id);
}
