using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Events;

public sealed record QuotationSubmittedForApproval(Guid QuotationId, string Number, Guid CustomerId, decimal Total, string Currency) : DomainEvent;
