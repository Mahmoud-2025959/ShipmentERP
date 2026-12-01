using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Events;

public sealed record ShipmentRequestReceived(Guid ShipmentRequestId, string Number, Guid CustomerId) : DomainEvent;
