using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Domain.Sales;

/// <summary>A customer's request to ship goods. Step 1 of the order-to-cash workflow.</summary>
public sealed class ShipmentRequest : AuditableEntity
{
    public string Number { get; private set; } = default!;
    public Guid CustomerId { get; private set; }
    public Guid? CustomerContactId { get; private set; }
    public Address Origin { get; private set; } = default!;
    public Address Destination { get; private set; } = default!;
    public Cargo Cargo { get; private set; } = default!;
    public DateOnly RequestedPickupDate { get; private set; }
    public string? Notes { get; private set; }
    public ShipmentRequestStatus Status { get; private set; }

    private ShipmentRequest() { }

    public static ShipmentRequest Create(
        string number, Guid customerId, Guid? customerContactId,
        Address origin, Address destination, Cargo cargo, DateOnly requestedPickupDate, string? notes)
    {
        if (origin == destination)
            throw new BusinessRuleException("ShipmentRequest.SameRoute", "Origin and destination cannot be the same.");

        var request = new ShipmentRequest
        {
            Number = Guard.NotEmpty(number, "ShipmentRequest.Number", 30),
            CustomerId = Guard.NotEmpty(customerId, "ShipmentRequest.CustomerId"),
            CustomerContactId = customerContactId,
            Origin = origin,
            Destination = destination,
            Cargo = cargo,
            RequestedPickupDate = requestedPickupDate,
            Notes = Guard.Optional(notes, "ShipmentRequest.Notes", 1000),
            Status = ShipmentRequestStatus.New
        };

        request.Raise(new ShipmentRequestReceived(request.Id, request.Number, request.CustomerId));
        return request;
    }

    internal void MarkQuoted()
    {
        if (Status == ShipmentRequestStatus.Cancelled)
            throw new BusinessRuleException("ShipmentRequest.Cancelled", "Cannot quote a cancelled request.");
        Status = ShipmentRequestStatus.Quoted;
    }

    public void Cancel()
    {
        if (Status == ShipmentRequestStatus.Quoted)
            throw new BusinessRuleException("ShipmentRequest.AlreadyQuoted", "A quoted request cannot be cancelled; cancel the quotation instead.");
        Status = ShipmentRequestStatus.Cancelled;
    }
}
