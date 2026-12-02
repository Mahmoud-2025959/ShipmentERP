using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Application.Procurement.EventHandlers;

/// <summary>
/// Step 6 of the workflow: when Operations flags that a shipment needs an external carrier,
/// Procurement opens a purchase request for it. Idempotent: at most one request in progress per shipment.
/// </summary>
internal sealed class OpenPurchaseRequestWhenShipmentNeedsCarrier : INotificationHandler<DomainEventNotification<ShipmentRequiresExternalCarrier>>
{
    private static readonly PurchaseRequestStatus[] InProgress =
    {
        PurchaseRequestStatus.Open, PurchaseRequestStatus.Quoted, PurchaseRequestStatus.Ordered
    };

    private readonly IApplicationDbContext _db;
    private readonly IDocumentNumberGenerator _numbers;
    private readonly ILogger<OpenPurchaseRequestWhenShipmentNeedsCarrier> _logger;

    public OpenPurchaseRequestWhenShipmentNeedsCarrier(
        IApplicationDbContext db, IDocumentNumberGenerator numbers, ILogger<OpenPurchaseRequestWhenShipmentNeedsCarrier> logger)
    {
        _db = db;
        _numbers = numbers;
        _logger = logger;
    }

    public async Task Handle(DomainEventNotification<ShipmentRequiresExternalCarrier> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;

        if (await _db.PurchaseRequests.AnyAsync(r => r.ShipmentId == e.ShipmentId && InProgress.Contains(r.Status), ct))
        {
            _logger.LogInformation("Purchase request for shipment {Number} already exists, skipping", e.Number);
            return;
        }

        var number = await _numbers.NextAsync(DocumentSequence.PurchaseRequest, ct);
        _db.PurchaseRequests.Add(PurchaseRequest.Open(number, e.ShipmentId, PurchaseRequestTexts.ForShipment(e)));
        await _db.SaveChangesAsync(ct);
    }
}
