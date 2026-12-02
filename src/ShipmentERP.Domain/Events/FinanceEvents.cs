using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Events;

public sealed record CustomerInvoiceIssued(
    Guid CustomerInvoiceId, string Number, Guid CustomerId, Guid ShipmentId, decimal Total, string Currency, DateOnly DueDate) : DomainEvent;

public sealed record CustomerInvoicePaid(Guid CustomerInvoiceId, string Number, Guid CustomerId) : DomainEvent;

public sealed record VendorInvoiceReceived(
    Guid VendorInvoiceId, string Number, Guid VendorId, Guid PurchaseOrderId, decimal Amount, string Currency) : DomainEvent;

public sealed record VendorInvoiceApproved(Guid VendorInvoiceId, string Number, Guid VendorId, Guid ShipmentId, decimal Amount) : DomainEvent;

public sealed record VendorInvoicePaid(Guid VendorInvoiceId, string Number, Guid VendorId) : DomainEvent;

public sealed record ExpenseRecorded(Guid ExpenseId, Guid? ShipmentId, decimal Amount, string Currency) : DomainEvent;
