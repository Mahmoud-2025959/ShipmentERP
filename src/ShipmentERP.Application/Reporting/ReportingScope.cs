using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Finance;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Reporting;

/// <summary>
/// Applies a <see cref="DashboardFilter"/> to the transactional tables. Every dashboard reads through these scopes,
/// so the same filter always selects the same records in every widget, drill-down and export.
/// </summary>
internal static class ReportingScope
{
    public static IQueryable<Shipment> ReportShipments(this IApplicationDbContext db, DashboardFilter filter, bool applyPeriod = true)
    {
        var shipments = db.Shipments.AsNoTracking();

        if (applyPeriod && filter.From.HasValue) shipments = shipments.Where(s => s.PlannedPickupDate >= filter.From);
        if (applyPeriod && filter.To.HasValue) shipments = shipments.Where(s => s.PlannedPickupDate <= filter.To);
        if (filter.CustomerId.HasValue) shipments = shipments.Where(s => s.CustomerId == filter.CustomerId);
        if (filter.VendorId.HasValue) shipments = shipments.Where(s => s.Assignments.Any(a => a.CarrierVendorId == filter.VendorId));
        if (filter.Status.HasValue) shipments = shipments.Where(s => s.Status == filter.Status);
        if (!string.IsNullOrWhiteSpace(filter.Destination))
        {
            var city = filter.Destination.Trim();
            shipments = shipments.Where(s => s.Destination.City == city);
        }

        return shipments;
    }

    /// <summary>Shipments matching the non-period dimensions, used to limit financial records to them.</summary>
    private static IQueryable<Guid> ScopedShipmentIds(this IApplicationDbContext db, DashboardFilter filter) =>
        db.ReportShipments(filter, applyPeriod: false).Select(s => s.Id);

    public static IQueryable<CustomerInvoice> ReportCustomerInvoices(this IApplicationDbContext db, DashboardFilter filter, bool applyPeriod = true)
    {
        var invoices = db.CustomerInvoices.AsNoTracking().Where(i => CustomerInvoice.ActiveStatuses.Contains(i.Status));

        if (applyPeriod && filter.From.HasValue) invoices = invoices.Where(i => i.InvoiceDate >= filter.From);
        if (applyPeriod && filter.To.HasValue) invoices = invoices.Where(i => i.InvoiceDate <= filter.To);
        if (filter.HasShipmentDimensions)
        {
            var ids = db.ScopedShipmentIds(filter);
            invoices = invoices.Where(i => ids.Contains(i.ShipmentId));
        }

        return invoices;
    }

    /// <summary>Vendor invoices whose amount is a confirmed cost.</summary>
    public static IQueryable<VendorInvoice> ReportVendorCosts(this IApplicationDbContext db, DashboardFilter filter, bool applyPeriod = true)
    {
        var invoices = db.VendorInvoices.AsNoTracking().Where(i => VendorInvoice.ConfirmedCostStatuses.Contains(i.Status));

        if (applyPeriod && filter.From.HasValue) invoices = invoices.Where(i => i.InvoiceDate >= filter.From);
        if (applyPeriod && filter.To.HasValue) invoices = invoices.Where(i => i.InvoiceDate <= filter.To);
        if (filter.VendorId.HasValue) invoices = invoices.Where(i => i.VendorId == filter.VendorId);
        if (filter.HasShipmentDimensions)
        {
            var ids = db.ScopedShipmentIds(filter);
            invoices = invoices.Where(i => ids.Contains(i.ShipmentId));
        }

        return invoices;
    }

    /// <summary>Approved purchase orders that are not invoiced yet: the carrier cost is known but not confirmed (accrual).</summary>
    public static IQueryable<PurchaseOrder> ReportAccruedOrders(this IApplicationDbContext db, DashboardFilter filter)
    {
        var orders = db.PurchaseOrders.AsNoTracking().Where(o =>
            o.Status == PurchaseOrderStatus.Approved &&
            !db.VendorInvoices.Any(i => i.PurchaseOrderId == o.Id && VendorInvoice.ConfirmedCostStatuses.Contains(i.Status)));

        if (filter.FromUtc.HasValue) orders = orders.Where(o => o.CreatedAtUtc >= filter.FromUtc);
        if (filter.ToUtcExclusive.HasValue) orders = orders.Where(o => o.CreatedAtUtc < filter.ToUtcExclusive);
        if (filter.VendorId.HasValue) orders = orders.Where(o => o.VendorId == filter.VendorId);
        if (filter.HasShipmentDimensions)
        {
            var ids = db.ScopedShipmentIds(filter);
            orders = orders.Where(o => ids.Contains(o.ShipmentId));
        }

        return orders;
    }

    public static IQueryable<Expense> ReportExpenses(this IApplicationDbContext db, DashboardFilter filter)
    {
        var expenses = db.Expenses.AsNoTracking();

        if (filter.From.HasValue) expenses = expenses.Where(e => e.IncurredOn >= filter.From);
        if (filter.To.HasValue) expenses = expenses.Where(e => e.IncurredOn <= filter.To);
        if (filter.HasShipmentDimensions)
        {
            // Overheads (no shipment) cannot be attributed to a customer, carrier or destination.
            var ids = db.ScopedShipmentIds(filter);
            expenses = expenses.Where(e => e.ShipmentId.HasValue && ids.Contains(e.ShipmentId.Value));
        }

        return expenses;
    }
}
