using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Application.Reporting;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Application.Vendors;

/// <summary>One carrier's performance (shipments, on-time rate, delays, costs, quality) — the vendor dashboard row for it.</summary>
public sealed record GetVendorPerformanceQuery(Guid VendorId, DateOnly? From, DateOnly? To) : IRequest<VendorPerformanceDto>;

internal sealed class GetVendorPerformanceHandler : IRequestHandler<GetVendorPerformanceQuery, VendorPerformanceDto>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _sender;

    public GetVendorPerformanceHandler(IApplicationDbContext db, ISender sender)
    {
        _db = db;
        _sender = sender;
    }

    public async Task<VendorPerformanceDto> Handle(GetVendorPerformanceQuery request, CancellationToken ct)
    {
        if (!await _db.Vendors.AnyAsync(v => v.Id == request.VendorId, ct))
            throw NotFoundException.For<Vendor>(request.VendorId);

        // Same computation as the vendor dashboard, so both always agree.
        var dashboard = await _sender.Send(
            new GetVendorDashboardQuery(new DashboardFilter(From: request.From, To: request.To, VendorId: request.VendorId)), ct);
        return dashboard.Vendors.SingleOrDefault()
            ?? throw new BusinessRuleException(VendorContractRules.NotACarrier);
    }
}

internal static class VendorContractRules
{
    public static readonly Error NotACarrier = Error.For<Vendor>(
        nameof(NotACarrier), "Performance figures are kept for carriers only.");
}
