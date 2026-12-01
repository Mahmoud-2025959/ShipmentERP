namespace ShipmentERP.Domain.Common;

/// <summary>
/// Something meaningful that happened inside the domain. Raised by aggregates and
/// dispatched (through the outbox) to other modules after the transaction commits.
/// </summary>
public interface IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredOnUtc { get; }
}
