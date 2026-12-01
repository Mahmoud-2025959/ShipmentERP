using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Events;

public sealed record QuotationRejected(Guid QuotationId, string Number, Guid CustomerId, string Reason) : DomainEvent;
