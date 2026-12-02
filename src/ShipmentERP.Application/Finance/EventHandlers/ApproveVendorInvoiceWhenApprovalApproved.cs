using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Finance;

namespace ShipmentERP.Application.Finance.EventHandlers;

/// <summary>An approved approval request for a vendor invoice approves the invoice, so it can be paid.</summary>
internal sealed class ApproveVendorInvoiceWhenApprovalApproved : INotificationHandler<DomainEventNotification<ApprovalRequestApproved>>
{
    private readonly IApplicationDbContext _db;

    public ApproveVendorInvoiceWhenApprovalApproved(IApplicationDbContext db) => _db = db;

    public async Task Handle(DomainEventNotification<ApprovalRequestApproved> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        if (e.DocumentType != ApprovableDocumentType.VendorInvoice) return;

        var invoice = await _db.VendorInvoices.FirstOrDefaultAsync(i => i.Id == e.DocumentId, ct);
        if (invoice is null || invoice.Status != VendorInvoiceStatus.PendingApproval) return; // already applied

        invoice.Approve();
        await _db.SaveChangesAsync(ct);
    }
}
