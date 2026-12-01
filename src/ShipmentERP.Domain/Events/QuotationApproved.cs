using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Events;

public sealed record QuotationApproved(Guid QuotationId, string Number, Guid CustomerId) : DomainEvent;
