using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;

namespace ShipmentERP.Domain.Procurement;

/// <summary>
/// Commitment to pay a carrier for transporting one shipment. Created from the selected vendor quotation,
/// approved according to the configured approval policy. Owned by Procurement.
/// </summary>
public sealed class PurchaseOrder : AuditableEntity
{
    public string Number { get; private set; } = default!;
    public Guid PurchaseRequestId { get; private set; }
    public Guid VendorQuotationId { get; private set; }
    public Guid ShipmentId { get; private set; }
    public Guid VendorId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = default!;
    public PurchaseOrderStatus Status { get; private set; }
    public string? RejectionReason { get; private set; }
    public string? CancellationReason { get; private set; }

    /// <summary>Statuses in which the order still blocks another order for the same purchase request.</summary>
    public static readonly IReadOnlyCollection<PurchaseOrderStatus> ActiveStatuses = new[]
    {
        PurchaseOrderStatus.Draft, PurchaseOrderStatus.PendingApproval, PurchaseOrderStatus.Approved
    };

    private PurchaseOrder() { }

    public static PurchaseOrder CreateFrom(PurchaseRequest request, VendorQuotation quotation, string number)
    {
        if (!quotation.IsSelected || quotation.PurchaseRequestId != request.Id)
            throw new BusinessRuleException(PurchaseRequestErrors.QuotationNotFound);

        var order = new PurchaseOrder
        {
            Number = Guard.NotEmpty(number, PurchaseOrderFields.Number),
            PurchaseRequestId = request.Id,
            VendorQuotationId = quotation.Id,
            ShipmentId = request.ShipmentId,
            VendorId = quotation.VendorId,
            Amount = quotation.Amount,
            Currency = Guard.NotEmpty(quotation.Currency, PurchaseOrderFields.Currency),
            Status = PurchaseOrderStatus.Draft
        };
        order.Raise(new PurchaseOrderCreated(
            order.Id, order.Number, order.PurchaseRequestId, order.ShipmentId, order.VendorId, order.Amount, order.Currency));
        return order;
    }

    public bool IsActive => ActiveStatuses.Contains(Status);

    public void SubmitForApproval()
    {
        EnsureStatus(PurchaseOrderStatus.Draft, PurchaseOrderOperation.Submit);
        Status = PurchaseOrderStatus.PendingApproval;
    }

    public void Approve()
    {
        EnsureStatus(PurchaseOrderStatus.PendingApproval, PurchaseOrderOperation.Approve);
        Status = PurchaseOrderStatus.Approved;
        Raise(new PurchaseOrderApproved(Id, Number, ShipmentId, VendorId, Amount, Currency));
    }

    public void Reject(string reason)
    {
        EnsureStatus(PurchaseOrderStatus.PendingApproval, PurchaseOrderOperation.Reject);
        RejectionReason = Guard.NotEmpty(reason, PurchaseOrderFields.RejectionReason);
        Status = PurchaseOrderStatus.Rejected;
        Raise(new PurchaseOrderRejected(Id, Number, PurchaseRequestId, RejectionReason));
    }

    public void Cancel(string reason)
    {
        if (!IsActive)
            throw new BusinessRuleException(PurchaseOrderErrors.InvalidStatus(PurchaseOrderOperation.Cancel, Status));

        CancellationReason = Guard.NotEmpty(reason, PurchaseOrderFields.CancellationReason);
        Status = PurchaseOrderStatus.Cancelled;
        Raise(new PurchaseOrderCancelled(Id, Number, PurchaseRequestId, CancellationReason));
    }

    private void EnsureStatus(PurchaseOrderStatus expected, PurchaseOrderOperation operation)
    {
        if (Status != expected)
            throw new BusinessRuleException(PurchaseOrderErrors.InvalidStatus(operation, Status));
    }
}
