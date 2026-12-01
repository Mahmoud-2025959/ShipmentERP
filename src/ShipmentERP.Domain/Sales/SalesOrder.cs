using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Domain.Sales;

/// <summary>
/// Confirmed commercial agreement created from an approved quotation.
/// Route, cargo and amounts are a document snapshot (the agreed terms), not duplicated master data.
/// </summary>
public sealed class SalesOrder : AuditableEntity
{
    public string Number { get; private set; } = default!;
    public Guid QuotationId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Address Origin { get; private set; } = default!;
    public Address Destination { get; private set; } = default!;
    public Cargo Cargo { get; private set; } = default!;
    public DateOnly RequestedPickupDate { get; private set; }
    public string Currency { get; private set; } = default!;
    public decimal Subtotal { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal Total { get; private set; }
    public SalesOrderStatus Status { get; private set; }
    public string? CancellationReason { get; private set; }

    private SalesOrder() { }

    public static SalesOrder CreateFromQuotation(Quotation quotation, ShipmentRequest request, string number)
    {
        if (quotation.ShipmentRequestId != request.Id)
            throw new BusinessRuleException("SalesOrder.RequestMismatch", "Quotation does not belong to this shipment request.");
        if (quotation.Status != QuotationStatus.Approved)
            throw new BusinessRuleException("SalesOrder.QuotationNotApproved", "Only an approved quotation can become a sales order.");

        var order = new SalesOrder
        {
            Number = Guard.NotEmpty(number, "SalesOrder.Number", 30),
            QuotationId = quotation.Id,
            CustomerId = quotation.CustomerId,
            // Owned value objects are copied (EF Core cannot share one owned instance between two owners).
            Origin = request.Origin with { },
            Destination = request.Destination with { },
            Cargo = request.Cargo with { },
            RequestedPickupDate = request.RequestedPickupDate,
            Currency = quotation.Currency,
            Subtotal = quotation.Subtotal,
            TaxAmount = quotation.TaxAmount,
            Total = quotation.Total,
            Status = SalesOrderStatus.Confirmed
        };

        quotation.MarkConverted(order.Id);
        order.Raise(new SalesOrderCreated(order.Id, order.Number, order.CustomerId, order.Total, order.Currency));
        return order;
    }

    internal void StartFulfillment()
    {
        if (Status != SalesOrderStatus.Confirmed)
            throw new BusinessRuleException("SalesOrder.InvalidStatus", $"Cannot fulfil a sales order in status {Status}.");
        Status = SalesOrderStatus.InFulfillment;
    }

    public void Complete()
    {
        if (Status != SalesOrderStatus.InFulfillment)
            throw new BusinessRuleException("SalesOrder.InvalidStatus", $"Cannot complete a sales order in status {Status}.");
        Status = SalesOrderStatus.Completed;
        Raise(new SalesOrderCompleted(Id, Number));
    }

    public void Cancel(string reason)
    {
        if (Status != SalesOrderStatus.Confirmed)
            throw new BusinessRuleException("SalesOrder.InvalidStatus", "Only a confirmed order that is not yet in fulfilment can be cancelled.");
        Status = SalesOrderStatus.Cancelled;
        CancellationReason = Guard.NotEmpty(reason, "SalesOrder.CancellationReason", 1000);
    }
}

