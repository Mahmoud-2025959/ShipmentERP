using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Common.Models;
using ShipmentERP.Application.Customers;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Vendors;

public sealed record GetVendorsQuery(VendorType? Type, VendorStatus? Status, string? Search) : IRequest<IReadOnlyList<VendorDto>>;

internal sealed class GetVendorsHandler : IRequestHandler<GetVendorsQuery, IReadOnlyList<VendorDto>>
{
    private readonly IApplicationDbContext _db;

    public GetVendorsHandler(IApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<VendorDto>> Handle(GetVendorsQuery request, CancellationToken ct)
    {
        var query = _db.Vendors.AsNoTracking();
        if (request.Type.HasValue) query = query.Where(v => v.Type == request.Type);
        if (request.Status.HasValue) query = query.Where(v => v.Status == request.Status);
        if (!string.IsNullOrWhiteSpace(request.Search))
            query = query.Where(v => v.Name.Contains(request.Search) || v.Code.Contains(request.Search));

        return await query.OrderBy(v => v.Name)
            .Select(v => new VendorDto(v.Id, v.Code, v.Name, v.Type, v.Status, v.Email, v.Phone, v.Address.City, v.BlockReason))
            .ToListAsync(ct);
    }
}
