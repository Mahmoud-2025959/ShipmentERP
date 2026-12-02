using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Procurement;

namespace ShipmentERP.Domain.Finance;

/// <summary>
/// A carrier's bill (step 15). It must match an approved purchase order and may not exceed it;
/// it is approved according to the vendor-invoice approval policy before it can be paid.
/// </summary>
public sealed class VendorInvoice : Invoice
{
    public string VendorReference { get; private set; } = default!;
    public Guid VendorId { get; private set; }
    public Guid PurchaseOrderId { get; private set; }
    public Guid ShipmentId { get; private set; }
    public VendorInvoiceStatus Status { get; private set; }
    public string? RejectionReason { get; private set; }

    /// <summary>Statuses that count as a cost and block a second invoice for the same purchase order.</summary>
    public static readonly IReadOnlyCollection<VendorInvoiceStatus> ActiveStatuses = new[]
    {
        VendorInvoiceStatus.PendingApproval, VendorInvoiceStatus.Approved, VendorInvoiceStatus.PartiallyPaid, VendorInvoiceStatus.Paid
    };

    /// <summary>Statuses whose amount is a confirmed cost of the shipment.</summary>
    public static readonly IReadOnlyCollection<VendorInvoiceStatus> ConfirmedCostStatuses = new[]
    {
        VendorInvoiceStatus.Approved, VendorInvoiceStatus.PartiallyPaid, VendorInvoiceStatus.Paid
    };

    /// <summary>Approved invoices with money still to pay (accounts payable).</summary>
    public static readonly IReadOnlyCollection<VendorInvoiceStatus> PayableStatuses = new[]
    {
        VendorInvoiceStatus.Approved, VendorInvoiceStatus.PartiallyPaid
    };

    private VendorInvoice() { }

    public static VendorInvoice Receive(
        string number, string vendorReference, PurchaseOrder order, decimal amount, DateOnly invoiceDate, DateOnly dueDate)
    {
        if (order.Status != PurchaseOrderStatus.Approved)
            throw new BusinessRuleException(VendorInvoiceErrors.PurchaseOrderNotApproved);
        if (amount > order.Amount)
            throw new BusinessRuleException(VendorInvoiceErrors.ExceedsPurchaseOrder(order.Amount, order.Currency));

        var invoice = new VendorInvoice
        {
            VendorReference = Guard.NotEmpty(vendorReference, VendorInvoiceFields.VendorReference),
            VendorId = order.VendorId,
            PurchaseOrderId = order.Id,
            ShipmentId = order.ShipmentId,
            Status = VendorInvoiceStatus.PendingApproval
        };
        invoice.SetDocument(number, order.Currency, amount, invoiceDate, dueDate);
        invoice.Raise(new VendorInvoiceReceived(
            invoice.Id, invoice.Number, invoice.VendorId, invoice.PurchaseOrderId, invoice.Total, invoice.Currency));
        return invoice;
    }

    public void Approve()
    {
        EnsureStatus(VendorInvoiceStatus.PendingApproval, VendorInvoiceOperation.Approve);
        Status = VendorInvoiceStatus.Approved;
        Raise(new VendorInvoiceApproved(Id, Number, VendorId, ShipmentId, Total));
    }

    public void Reject(string reason)
    {
        EnsureStatus(VendorInvoiceStatus.PendingApproval, VendorInvoiceOperation.Reject);
        RejectionReason = Guard.NotEmpty(reason, VendorInvoiceFields.RejectionReason);
        Status = VendorInvoiceStatus.Rejected;
    }

    public void RecordPayment(decimal amount, string currency)
    {
        if (Status is not (VendorInvoiceStatus.Approved or VendorInvoiceStatus.PartiallyPaid))
            throw new BusinessRuleException(VendorInvoiceErrors.InvalidStatus(VendorInvoiceOperation.Pay, Status));

        ApplyPayment(amount, currency);
        Status = IsFullyPaid ? VendorInvoiceStatus.Paid : VendorInvoiceStatus.PartiallyPaid;
        if (IsFullyPaid)
            Raise(new VendorInvoicePaid(Id, Number, VendorId));
    }

    private void EnsureStatus(VendorInvoiceStatus expected, VendorInvoiceOperation operation)
    {
        if (Status != expected)
            throw new BusinessRuleException(VendorInvoiceErrors.InvalidStatus(operation, Status));
    }
}
