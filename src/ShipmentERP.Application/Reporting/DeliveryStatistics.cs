using Microsoft.EntityFrameworkCore;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Application.Reporting;

/// <summary>One delivered shipment, with the carrier that delivered it (null = own fleet).</summary>
internal sealed record DeliveryRecord(Guid ShipmentId, Guid? CarrierVendorId, DateTime? DispatchedAtUtc, DateTime DeliveredAtUtc, DateOnly PlannedDeliveryDate)
{
    public bool IsLate => ShipmentMetrics.IsLateDelivery(DeliveredAtUtc, PlannedDeliveryDate);

    public double TransitDays => (DeliveredAtUtc - (DispatchedAtUtc ?? DeliveredAtUtc)).TotalDays;
}

/// <summary>Delivery performance shared by the executive, operations and vendor dashboards.</summary>
internal static class DeliveryStatistics
{
    /// <summary>Only the few columns needed for on-time and transit-time figures of delivered shipments are read.</summary>
    public static Task<List<DeliveryRecord>> LoadDeliveriesAsync(this IQueryable<Shipment> shipments, CancellationToken ct) =>
        shipments
            .Where(s => s.Status == ShipmentStatus.Delivered && s.DeliveredAtUtc.HasValue)
            .Select(s => new DeliveryRecord(
                s.Id,
                s.Assignments.Where(a => a.IsActive).Select(a => a.CarrierVendorId).FirstOrDefault(),
                s.DispatchedAtUtc,
                s.DeliveredAtUtc!.Value,
                s.PlannedDeliveryDate))
            .ToListAsync(ct);

    public static DeliveryPerformanceDto Summarize(this IReadOnlyCollection<DeliveryRecord> deliveries)
    {
        var late = deliveries.Count(d => d.IsLate);
        var averageDays = deliveries.Count == default
            ? decimal.Zero
            : Math.Round((decimal)deliveries.Average(d => d.TransitDays), ReportingDefaults.DaysDecimals);

        return new DeliveryPerformanceDto(
            deliveries.Count, deliveries.Count - late, late, ReportingDefaults.Rate(deliveries.Count - late, deliveries.Count), averageDays);
    }
}
