using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Finance;

/// <summary>
/// Gathers revenue and costs of a shipment from Sales, Finance and Procurement and lets the domain
/// (<see cref="ShipmentProfitability"/>) compute the result. Reused by the BI module.
/// </summary>
public interface IShipmentProfitabilityCalculator
{
    Task<ShipmentProfitability> CalculateAsync(Guid shipmentId, CancellationToken cancellationToken);
}

internal sealed class ShipmentProfitabilityCalculator : IShipmentProfitabilityCalculator
{
    private readonly IApplicationDbContext _db;

    public ShipmentProfitabilityCalculator(IApplicationDbContext db) => _db = db;

    public async Task<ShipmentProfitability> CalculateAsync(Guid shipmentId, CancellationToken ct)
    {
        var salesOrderId = await _db.Shipments.Where(s => s.Id == shipmentId).Select(s => (Guid?)s.SalesOrderId).FirstOrDefaultAsync(ct)
            ?? throw NotFoundException.For<Shipment>(shipmentId);

        // Revenue (without tax): issued invoices, otherwise the booked sales order value.
        var invoicedRevenue = await _db.CustomerInvoices
            .Where(i => i.ShipmentId == shipmentId && CustomerInvoice.ActiveStatuses.Contains(i.Status))
            .SumAsync(i => (decimal?)i.Subtotal, ct);
        var revenue = invoicedRevenue
            ?? await _db.SalesOrders.Where(o => o.Id == salesOrderId).Select(o => o.Subtotal).FirstAsync(ct);

        // Carrier cost: confirmed vendor invoices, plus approved orders that are not invoiced yet (estimate).
        var invoicedCost = await _db.VendorInvoices
            .Where(i => i.ShipmentId == shipmentId && VendorInvoice.ConfirmedCostStatuses.Contains(i.Status))
            .SumAsync(i => (decimal?)i.Total, ct) ?? decimal.Zero;
        var uninvoicedOrders = await _db.PurchaseOrders
            .Where(o => o.ShipmentId == shipmentId && o.Status == PurchaseOrderStatus.Approved &&
                        !_db.VendorInvoices.Any(i => i.PurchaseOrderId == o.Id && VendorInvoice.ConfirmedCostStatuses.Contains(i.Status)))
            .SumAsync(o => (decimal?)o.Amount, ct);

        var expenses = await _db.Expenses.Where(e => e.ShipmentId == shipmentId).SumAsync(e => (decimal?)e.Amount, ct) ?? decimal.Zero;

        return new ShipmentProfitability(
            revenue,
            RevenueIsInvoiced: invoicedRevenue.HasValue,
            CarrierCost: invoicedCost + (uninvoicedOrders ?? decimal.Zero),
            CarrierCostIsEstimated: uninvoicedOrders.HasValue,
            Expenses: expenses);
    }
}
