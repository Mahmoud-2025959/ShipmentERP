using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Finance;

namespace ShipmentERP.Application.Finance.EventHandlers;

/// <summary>A rejected approval request for a vendor invoice rejects the invoice with the approver's reason.</summary>
internal sealed class RejectVendorInvoiceWhenApprovalRejected : INotificationHandler<DomainEventNotification<ApprovalRequestRejected>>
{
    private readonly IApplicationDbContext _db;

    public RejectVendorInvoiceWhenApprovalRejected(IApplicationDbContext db) => _db = db;

    public async Task Handle(DomainEventNotification<ApprovalRequestRejected> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        if (e.DocumentType != ApprovableDocumentType.VendorInvoice) return;

        var invoice = await _db.VendorInvoices.FirstOrDefaultAsync(i => i.Id == e.DocumentId, ct);
        if (invoice is null || invoice.Status != VendorInvoiceStatus.PendingApproval) return; // already applied

        invoice.Reject(e.Reason);
        await _db.SaveChangesAsync(ct);
    }
}
