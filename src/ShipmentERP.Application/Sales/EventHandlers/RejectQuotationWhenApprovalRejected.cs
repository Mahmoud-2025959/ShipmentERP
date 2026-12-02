using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Sales.EventHandlers;

/// <summary>A rejected approval request for a quotation rejects the quotation with the approver's reason.</summary>
internal sealed class RejectQuotationWhenApprovalRejected : INotificationHandler<DomainEventNotification<ApprovalRequestRejected>>
{
    private readonly IApplicationDbContext _db;

    public RejectQuotationWhenApprovalRejected(IApplicationDbContext db) => _db = db;

    public async Task Handle(DomainEventNotification<ApprovalRequestRejected> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        if (e.DocumentType != ApprovableDocumentType.Quotation) return;

        var quotation = await _db.Quotations.FirstOrDefaultAsync(q => q.Id == e.DocumentId, ct);
        if (quotation is null || quotation.Status != QuotationStatus.PendingApproval) return;

        quotation.Reject(e.Reason);
        await _db.SaveChangesAsync(ct);
    }
}
