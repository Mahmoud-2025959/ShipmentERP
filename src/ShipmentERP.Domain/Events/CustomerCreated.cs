using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Events;

public sealed record CustomerCreated(Guid CustomerId, string Code, string Name) : DomainEvent;
