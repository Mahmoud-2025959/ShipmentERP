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

/// <summary>Step 16 / ERP-10: revenue, costs and profit of one shipment.</summary>
public sealed record GetShipmentProfitabilityQuery(Guid ShipmentId) : IRequest<ShipmentProfitabilityDto>;

internal sealed class GetShipmentProfitabilityHandler : IRequestHandler<GetShipmentProfitabilityQuery, ShipmentProfitabilityDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IShipmentProfitabilityCalculator _calculator;

    public GetShipmentProfitabilityHandler(IApplicationDbContext db, IShipmentProfitabilityCalculator calculator)
    {
        _db = db;
        _calculator = calculator;
    }

    public async Task<ShipmentProfitabilityDto> Handle(GetShipmentProfitabilityQuery request, CancellationToken ct)
    {
        var p = await _calculator.CalculateAsync(request.ShipmentId, ct);
        var number = await _db.Shipments.Where(s => s.Id == request.ShipmentId).Select(s => s.Number).FirstAsync(ct);

        return new ShipmentProfitabilityDto(
            request.ShipmentId, number, p.Revenue, p.RevenueIsInvoiced, p.CarrierCost, p.CarrierCostIsEstimated,
            p.Expenses, p.TotalCost, p.Profit, p.Margin, p.IsEstimate);
    }
}
