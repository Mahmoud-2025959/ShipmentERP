namespace ShipmentERP.Domain.Common;

/// <summary>
/// Something meaningful that happened inside the domain. Raised by aggregates and
/// dispatched (through the outbox) to other modules after the transaction commits.
/// The time it occurred is recorded by the outbox from the application clock, so the domain never reads the system clock.
/// </summary>
public interface IDomainEvent
{
    Guid EventId { get; }
}
