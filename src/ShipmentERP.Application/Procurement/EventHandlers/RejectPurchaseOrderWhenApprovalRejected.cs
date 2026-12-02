using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Application.Procurement.EventHandlers;

/// <summary>A rejected approval request for a purchase order rejects the order with the approver's reason.</summary>
internal sealed class RejectPurchaseOrderWhenApprovalRejected : INotificationHandler<DomainEventNotification<ApprovalRequestRejected>>
{
    private readonly IApplicationDbContext _db;

    public RejectPurchaseOrderWhenApprovalRejected(IApplicationDbContext db) => _db = db;

    public async Task Handle(DomainEventNotification<ApprovalRequestRejected> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        if (e.DocumentType != ApprovableDocumentType.PurchaseOrder) return;

        var order = await _db.PurchaseOrders.FirstOrDefaultAsync(o => o.Id == e.DocumentId, ct);
        if (order is null || order.Status != PurchaseOrderStatus.PendingApproval) return; // already applied

        order.Reject(e.Reason);
        await _db.SaveChangesAsync(ct);
    }
}
