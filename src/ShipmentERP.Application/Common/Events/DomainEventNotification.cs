using MediatR;
using ShipmentERP.Domain.Common;

namespace ShipmentERP.Application.Common.Events;

/// <summary>
/// Wraps a domain event so it can be published through MediatR without the Domain depending on MediatR.
/// Handlers implement INotificationHandler&lt;DomainEventNotification&lt;TEvent&gt;&gt;.
/// </summary>
public sealed class DomainEventNotification<TEvent> : INotification where TEvent : IDomainEvent
{
    public DomainEventNotification(TEvent domainEvent)
    {
        DomainEvent = domainEvent;
    }

    public TEvent DomainEvent { get; }
}
