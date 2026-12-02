using MediatR;
using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Sales.EventHandlers;

/// <summary>The sales order is fulfilled once its shipment is delivered. Idempotent.</summary>
internal sealed class CompleteSalesOrderWhenShipmentDelivered : INotificationHandler<DomainEventNotification<ShipmentDelivered>>
{
    private readonly IApplicationDbContext _db;

    public CompleteSalesOrderWhenShipmentDelivered(IApplicationDbContext db) => _db = db;

    public async Task Handle(DomainEventNotification<ShipmentDelivered> notification, CancellationToken ct)
    {
        var order = await _db.SalesOrders.FirstOrDefaultAsync(o => o.Id == notification.DomainEvent.SalesOrderId, ct);
        if (order is null || order.Status != SalesOrderStatus.InFulfillment) return; // already completed

        order.Complete();
        await _db.SaveChangesAsync(ct);
    }
}
