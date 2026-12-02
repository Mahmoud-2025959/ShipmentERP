using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShipmentERP.Application.Common.Events;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Application.Sales.EventHandlers;

/// <summary>Step 3 of the workflow: an approved quotation becomes a sales order automatically.</summary>
internal sealed class CreateSalesOrderWhenQuotationApproved : INotificationHandler<DomainEventNotification<QuotationApproved>>
{
    private readonly ISender _sender;

    public CreateSalesOrderWhenQuotationApproved(ISender sender) => _sender = sender;

    public Task Handle(DomainEventNotification<QuotationApproved> notification, CancellationToken ct) =>
        _sender.Send(new ConvertQuotationToSalesOrderCommand(notification.DomainEvent.QuotationId), ct);
}
