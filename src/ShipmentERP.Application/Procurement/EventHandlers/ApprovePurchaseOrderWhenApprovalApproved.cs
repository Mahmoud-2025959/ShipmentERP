using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Application.Procurement.EventHandlers;

/// <summary>Step 8: an approved approval request for a purchase order approves the order.</summary>
internal sealed class ApprovePurchaseOrderWhenApprovalApproved : INotificationHandler<DomainEventNotification<ApprovalRequestApproved>>
{
    private readonly IApplicationDbContext _db;

    public ApprovePurchaseOrderWhenApprovalApproved(IApplicationDbContext db) => _db = db;

    public async Task Handle(DomainEventNotification<ApprovalRequestApproved> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        if (e.DocumentType != ApprovableDocumentType.PurchaseOrder) return;

        var order = await _db.PurchaseOrders.FirstOrDefaultAsync(o => o.Id == e.DocumentId, ct);
        if (order is null || order.Status != PurchaseOrderStatus.PendingApproval) return; // already applied

        order.Approve();
        await _db.SaveChangesAsync(ct);
    }
}
