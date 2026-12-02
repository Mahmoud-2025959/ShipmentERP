using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.Sales;
using ShipmentERP.Domain.Shipments;

namespace ShipmentERP.Domain.Finance;

/// <summary>
/// Bill to the customer for one delivered shipment (step 14). Amounts are copied from the sales order,
/// which copied them from the approved quotation, so Sales and Finance always show the same numbers.
/// </summary>
public sealed class CustomerInvoice : Invoice
{
    public Guid CustomerId { get; private set; }
    public Guid ShipmentId { get; private set; }
    public Guid SalesOrderId { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal TaxAmount { get; private set; }
    public CustomerInvoiceStatus Status { get; private set; }
    public string? CancellationReason { get; private set; }

    /// <summary>Statuses that count as revenue and block a second invoice for the same shipment.</summary>
    public static readonly IReadOnlyCollection<CustomerInvoiceStatus> ActiveStatuses = new[]
    {
        CustomerInvoiceStatus.Issued, CustomerInvoiceStatus.PartiallyPaid, CustomerInvoiceStatus.Paid
    };

    /// <summary>Statuses with money still to collect (accounts receivable).</summary>
    public static readonly IReadOnlyCollection<CustomerInvoiceStatus> ReceivableStatuses = new[]
    {
        CustomerInvoiceStatus.Issued, CustomerInvoiceStatus.PartiallyPaid
    };

    private CustomerInvoice() { }

    public static CustomerInvoice IssueForDeliveredShipment(
        string number, Shipment shipment, SalesOrder order, DateOnly issueDate, int paymentTermsDays)
    {
        if (shipment.Status != ShipmentStatus.Delivered || shipment.SalesOrderId != order.Id)
            throw new BusinessRuleException(CustomerInvoiceErrors.ShipmentNotDelivered);

        var invoice = new CustomerInvoice
        {
            CustomerId = order.CustomerId,
            ShipmentId = shipment.Id,
            SalesOrderId = order.Id,
            Subtotal = order.Subtotal,
            TaxAmount = order.TaxAmount,
            Status = CustomerInvoiceStatus.Issued
        };
        invoice.SetDocument(number, order.Currency, order.Total, issueDate, issueDate.AddDays(paymentTermsDays));
        invoice.Raise(new CustomerInvoiceIssued(
            invoice.Id, invoice.Number, invoice.CustomerId, invoice.ShipmentId, invoice.Total, invoice.Currency, invoice.DueDate));
        return invoice;
    }

    public void RecordPayment(decimal amount, string currency)
    {
        if (Status is not (CustomerInvoiceStatus.Issued or CustomerInvoiceStatus.PartiallyPaid))
            throw new BusinessRuleException(CustomerInvoiceErrors.NotPayable(Status));

        ApplyPayment(amount, currency);
        Status = IsFullyPaid ? CustomerInvoiceStatus.Paid : CustomerInvoiceStatus.PartiallyPaid;
        if (IsFullyPaid)
            Raise(new CustomerInvoicePaid(Id, Number, CustomerId));
    }

    public void Cancel(string reason)
    {
        if (Status != CustomerInvoiceStatus.Issued || AmountPaid > decimal.Zero)
            throw new BusinessRuleException(CustomerInvoiceErrors.CannotCancel(Status));

        CancellationReason = Guard.NotEmpty(reason, CustomerInvoiceFields.CancellationReason);
        Status = CustomerInvoiceStatus.Cancelled;
    }
}
