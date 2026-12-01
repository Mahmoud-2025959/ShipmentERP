using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Sales.EventHandlers;

/// <summary>
/// Sales reacts to approval decisions on its quotations. All handlers are idempotent because the
/// outbox guarantees at-least-once delivery.
/// </summary>
internal sealed class QuotationApprovalHandlers :
    INotificationHandler<DomainEventNotification<ApprovalRequestApproved>>,
    INotificationHandler<DomainEventNotification<ApprovalRequestRejected>>
{
    private readonly IApplicationDbContext _db;
    private readonly ILogger<QuotationApprovalHandlers> _logger;

    public QuotationApprovalHandlers(IApplicationDbContext db, ILogger<QuotationApprovalHandlers> logger)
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

/// <summary>Step 3 of the workflow: an approved quotation becomes a sales order automatically.</summary>
internal sealed class CreateSalesOrderWhenQuotationApproved : INotificationHandler<DomainEventNotification<QuotationApproved>>
{
    private readonly ISender _sender;

    public CreateSalesOrderWhenQuotationApproved(ISender sender) => _sender = sender;

    public Task Handle(DomainEventNotification<QuotationApproved> notification, CancellationToken ct) =>
        _sender.Send(new ConvertQuotationToSalesOrderCommand(notification.DomainEvent.QuotationId), ct);
}
