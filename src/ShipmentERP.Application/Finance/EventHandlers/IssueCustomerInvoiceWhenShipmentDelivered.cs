using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Finance;

namespace ShipmentERP.Application.Finance.EventHandlers;

/// <summary>
/// Step 14: Finance issues the customer invoice as soon as the shipment is delivered.
/// Idempotent: one active invoice per shipment (also guarded by a filtered unique index).
/// </summary>
internal sealed class IssueCustomerInvoiceWhenShipmentDelivered : INotificationHandler<DomainEventNotification<ShipmentDelivered>>
{
    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;
    private readonly ILogger<IssueCustomerInvoiceWhenShipmentDelivered> _logger;

    public IssueCustomerInvoiceWhenShipmentDelivered(
        IApplicationDbContext db, IDocumentNumberGenerator numbers, ILogger<IssueCustomerInvoiceWhenShipmentDelivered> logger)
    {
        _db = db;
        _numbers = numbers;
        _logger = logger;
    }

    public async Task Handle(DomainEventNotification<ShipmentDelivered> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;

        if (await _db.CustomerInvoices.AnyAsync(i => i.ShipmentId == e.ShipmentId && CustomerInvoice.ActiveStatuses.Contains(i.Status), ct))
        {
            _logger.LogInformation("Shipment {Number} is already invoiced, skipping", e.Number);
            return;
        }

        var shipment = await _db.Shipments.FirstAsync(s => s.Id == e.ShipmentId, ct);
        var order = await _db.SalesOrders.FirstAsync(o => o.Id == e.SalesOrderId, ct);
        var paymentTermsDays = await _db.Customers.Where(c => c.Id == e.CustomerId).Select(c => c.PaymentTermsDays).FirstAsync(ct);

        var number = await _numbers.NextAsync(DocumentSequence.CustomerInvoice, ct);
        var invoice = CustomerInvoice.IssueForDeliveredShipment(
            number, shipment, order, DateOnly.FromDateTime(e.DeliveredAtUtc), paymentTermsDays);

        _db.CustomerInvoices.Add(invoice);
        await _db.SaveChangesAsync(ct);
    }
}
