using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Events;

public sealed record SalesOrderCreated(Guid SalesOrderId, string Number, Guid CustomerId, decimal Total, string Currency) : DomainEvent;

public sealed record SalesOrderCompleted(Guid SalesOrderId, string Number) : DomainEvent;
