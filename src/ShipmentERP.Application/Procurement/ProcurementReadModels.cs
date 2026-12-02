using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Application.Procurement;

public sealed record PurchaseRequestListItemDto(
    Guid Id, string Number, Guid ShipmentId, string ShipmentNumber, PurchaseRequestStatus Status, int QuotationCount, DateTime CreatedAtUtc);

public sealed record VendorQuotationDto(
    Guid Id, Guid VendorId, string VendorName, decimal Amount, string Currency, int TransitDays, DateOnly ValidUntil, string? Notes, bool IsSelected);

public sealed record PurchaseRequestDetailsDto(
    Guid Id, string Number, Guid ShipmentId, string ShipmentNumber, string Reason, PurchaseRequestStatus Status, string? CancellationReason,
    DateTime CreatedAtUtc, IReadOnlyList<VendorQuotationDto> Quotations, Guid? ActivePurchaseOrderId, string? ActivePurchaseOrderNumber);

public sealed record PurchaseOrderDto(
    Guid Id, string Number, Guid PurchaseRequestId, string PurchaseRequestNumber, Guid ShipmentId, string ShipmentNumber,
    Guid VendorId, string VendorName, decimal Amount, string Currency, PurchaseOrderStatus Status,
    string? RejectionReason, string? CancellationReason, Guid? PendingApprovalId, string? PendingApprovalRole, DateTime CreatedAtUtc);

/// <summary>The purchase order read model, shared by the list and detail queries.</summary>
internal static class PurchaseOrderProjection
{
    public static IQueryable<PurchaseOrderDto> ProjectPurchaseOrders(this IApplicationDbContext db, IQueryable<PurchaseOrder> orders) =>
        from o in orders
        join r in db.PurchaseRequests on o.PurchaseRequestId equals r.Id
        join s in db.Shipments on o.ShipmentId equals s.Id
        join v in db.Vendors on o.VendorId equals v.Id
        let pending = db.ApprovalRequests.FirstOrDefault(a =>
            a.DocumentType == ApprovableDocumentType.PurchaseOrder && a.DocumentId == o.Id && a.Status == ApprovalStatus.Pending)
        orderby o.CreatedAtUtc descending
        select new PurchaseOrderDto(
            o.Id, o.Number, o.PurchaseRequestId, r.Number, o.ShipmentId, s.Number, o.VendorId, v.Name, o.Amount, o.Currency, o.Status,
            o.RejectionReason, o.CancellationReason,
            pending != null ? (Guid?)pending.Id : null, pending != null ? pending.RequiredRole : null,
            o.CreatedAtUtc);
}
