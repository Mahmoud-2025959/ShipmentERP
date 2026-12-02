using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Finance;

namespace ShipmentERP.Application.Finance;

public sealed record CustomerInvoiceDto(
    Guid Id, string Number, Guid CustomerId, string CustomerName, Guid ShipmentId, string ShipmentNumber, Guid SalesOrderId,
    string Currency, decimal Subtotal, decimal TaxAmount, decimal Total, decimal AmountPaid, decimal Outstanding,
    DateOnly InvoiceDate, DateOnly DueDate, CustomerInvoiceStatus Status, bool IsOverdue, string? CancellationReason, DateTime CreatedAtUtc);

public sealed record VendorInvoiceDto(
    Guid Id, string Number, string VendorReference, Guid VendorId, string VendorName, Guid PurchaseOrderId, string PurchaseOrderNumber,
    Guid ShipmentId, string ShipmentNumber, string Currency, decimal Total, decimal AmountPaid, decimal Outstanding,
    DateOnly InvoiceDate, DateOnly DueDate, VendorInvoiceStatus Status, string? RejectionReason,
    Guid? PendingApprovalId, string? PendingApprovalRole, DateTime CreatedAtUtc);

public sealed record PaymentDto(
    Guid Id, string Number, PaymentDirection Direction, Guid? CustomerInvoiceId, Guid? VendorInvoiceId,
    decimal Amount, string Currency, PaymentMethod Method, DateOnly PaidOn, string? Reference);

public sealed record ExpenseDto(
    Guid Id, Guid? ShipmentId, string? ShipmentNumber, Guid? VendorId, ExpenseCategory Category, string Description,
    decimal Amount, string Currency, DateOnly IncurredOn);

public sealed record ShipmentProfitabilityDto(
    Guid ShipmentId, string ShipmentNumber, decimal Revenue, bool RevenueIsInvoiced, decimal CarrierCost, bool CarrierCostIsEstimated,
    decimal Expenses, decimal TotalCost, decimal Profit, decimal? Margin, bool IsEstimate);

/// <summary>Invoice read models, shared by the list and detail queries so both always show the same data.</summary>
internal static class InvoiceProjections
{
    /// <summary>Statuses with money still to collect.</summary>
    public static readonly CustomerInvoiceStatus[] OpenCustomerStatuses = { CustomerInvoiceStatus.Issued, CustomerInvoiceStatus.PartiallyPaid };

    public static IQueryable<CustomerInvoiceDto> ProjectCustomerInvoices(
        this IApplicationDbContext db, IQueryable<CustomerInvoice> invoices, DateOnly today) =>
        from i in invoices
        join c in db.Customers on i.CustomerId equals c.Id
        join s in db.Shipments on i.ShipmentId equals s.Id
        orderby i.InvoiceDate descending, i.Number descending
        select new CustomerInvoiceDto(
            i.Id, i.Number, i.CustomerId, c.Name, i.ShipmentId, s.Number, i.SalesOrderId,
            i.Currency, i.Subtotal, i.TaxAmount, i.Total, i.AmountPaid, i.Total - i.AmountPaid,
            i.InvoiceDate, i.DueDate, i.Status, OpenCustomerStatuses.Contains(i.Status) && i.DueDate < today,
            i.CancellationReason, i.CreatedAtUtc);

    public static IQueryable<VendorInvoiceDto> ProjectVendorInvoices(this IApplicationDbContext db, IQueryable<VendorInvoice> invoices) =>
        from i in invoices
        join v in db.Vendors on i.VendorId equals v.Id
        join o in db.PurchaseOrders on i.PurchaseOrderId equals o.Id
        join s in db.Shipments on i.ShipmentId equals s.Id
        let pending = db.ApprovalRequests.FirstOrDefault(a =>
            a.DocumentType == ApprovableDocumentType.VendorInvoice && a.DocumentId == i.Id && a.Status == ApprovalStatus.Pending)
        orderby i.InvoiceDate descending, i.Number descending
        select new VendorInvoiceDto(
            i.Id, i.Number, i.VendorReference, i.VendorId, v.Name, i.PurchaseOrderId, o.Number, i.ShipmentId, s.Number,
            i.Currency, i.Total, i.AmountPaid, i.Total - i.AmountPaid, i.InvoiceDate, i.DueDate, i.Status, i.RejectionReason,
            pending != null ? (Guid?)pending.Id : null, pending != null ? pending.RequiredRole : null, i.CreatedAtUtc);

}
