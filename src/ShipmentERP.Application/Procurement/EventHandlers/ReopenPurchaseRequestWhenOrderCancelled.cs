using MediatR;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Procurement.EventHandlers;

/// <summary>A cancelled purchase order sends its purchase request back so another quotation can be selected.</summary>
internal sealed class ReopenPurchaseRequestWhenOrderCancelled : INotificationHandler<DomainEventNotification<PurchaseOrderCancelled>>
{
    private readonly IPurchaseRequestRepository _requests;

    public ReopenPurchaseRequestWhenOrderCancelled(IPurchaseRequestRepository requests) => _requests = requests;

    public async Task Handle(DomainEventNotification<PurchaseOrderCancelled> notification, CancellationToken ct)
    {
        var request = await _requests.GetForUpdateAsync(notification.DomainEvent.PurchaseRequestId, ct);
        request.ReopenForSelection(); // no-op when already reopened (at-least-once delivery)
        await _requests.SaveChangesAsync(ct);
    }
}
