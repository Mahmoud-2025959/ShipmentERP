using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Sales.EventHandlers;

// Sales reacts to approval decisions on its quotations. Every handler is idempotent because the
// outbox guarantees at-least-once delivery.

/// <summary>An approved approval request for a quotation approves the quotation.</summary>
internal sealed class ApproveQuotationWhenApprovalApproved : INotificationHandler<DomainEventNotification<ApprovalRequestApproved>>
{
    private readonly IApplicationDbContext _db;
    private readonly ILogger<ApproveQuotationWhenApprovalApproved> _logger;

    public ApproveQuotationWhenApprovalApproved(IApplicationDbContext db, ILogger<ApproveQuotationWhenApprovalApproved> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Handle(DomainEventNotification<ApprovalRequestApproved> notification, CancellationToken ct)
    {
        var e = notification.DomainEvent;
        if (e.DocumentType != ApprovableDocumentType.Quotation) return;

        var quotation = await _db.Quotations.FirstOrDefaultAsync(q => q.Id == e.DocumentId, ct);
        if (quotation is null || quotation.Status != QuotationStatus.PendingApproval)
        {
            _logger.LogInformation("Quotation {Number} approval already applied, skipping", e.DocumentNumber);
            return;
        }

        quotation.Approve();
        await _db.SaveChangesAsync(ct);
    }
}
