using MediatR;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Procurement.EventHandlers;

/// <summary>A rejected purchase order sends its purchase request back so another quotation can be selected.</summary>
internal sealed class ReopenPurchaseRequestWhenOrderRejected : INotificationHandler<DomainEventNotification<PurchaseOrderRejected>>
{
    private readonly IPurchaseRequestRepository _requests;

    public ReopenPurchaseRequestWhenOrderRejected(IPurchaseRequestRepository requests) => _requests = requests;

    public async Task Handle(DomainEventNotification<PurchaseOrderRejected> notification, CancellationToken ct)
    {
        var request = await _requests.GetForUpdateAsync(notification.DomainEvent.PurchaseRequestId, ct);
        request.ReopenForSelection(); // no-op when already reopened (at-least-once delivery)
        await _requests.SaveChangesAsync(ct);
    }
}
