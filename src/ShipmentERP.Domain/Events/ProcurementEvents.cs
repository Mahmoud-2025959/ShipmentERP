using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Events;

public sealed record PurchaseRequestOpened(Guid PurchaseRequestId, string Number, Guid ShipmentId) : DomainEvent;

public sealed record PurchaseOrderCreated(
    Guid PurchaseOrderId, string Number, Guid PurchaseRequestId, Guid ShipmentId, Guid VendorId, decimal Amount, string Currency) : DomainEvent;

public sealed record PurchaseOrderApproved(
    Guid PurchaseOrderId, string Number, Guid ShipmentId, Guid VendorId, decimal Amount, string Currency) : DomainEvent;

public sealed record PurchaseOrderRejected(Guid PurchaseOrderId, string Number, Guid PurchaseRequestId, string Reason) : DomainEvent;

public sealed record PurchaseOrderCancelled(Guid PurchaseOrderId, string Number, Guid PurchaseRequestId, string Reason) : DomainEvent;
