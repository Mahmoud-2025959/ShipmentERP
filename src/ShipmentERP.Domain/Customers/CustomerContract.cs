using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Customers;

/// <summary>A service agreement with a customer: validity and the agreed discount on quoted prices.</summary>
public sealed class CustomerContract : AuditableEntity
{
    public const decimal MaxDiscountRate = 0.5m;

    public string Number { get; private set; } = default!;
    public Guid CustomerId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    /// <summary>Discount on list prices (0.05 = 5 %).</summary>
    public decimal DiscountRate { get; private set; }
    public string? Terms { get; private set; }
    public ContractStatus Status { get; private set; }
    public string? TerminationReason { get; private set; }

    private CustomerContract() { }

    public static CustomerContract Sign(string number, Customer customer, DateOnly startDate, DateOnly endDate, decimal discountRate, string? terms)
    {
        customer.EnsureCanTrade();
        if (endDate < startDate)
            throw new BusinessRuleException(CustomerContractErrors.InvalidPeriod);
        if (discountRate < decimal.Zero || discountRate > MaxDiscountRate)
            throw new BusinessRuleException(ValidationErrors.OutOfRange(CustomerContractFields.DiscountRate.Name, decimal.Zero, MaxDiscountRate));

        return new CustomerContract
        {
            Number = Guard.NotEmpty(number, CustomerContractFields.Number).ToUpperInvariant(),
            CustomerId = customer.Id,
            StartDate = startDate,
            EndDate = endDate,
            DiscountRate = discountRate,
            Terms = Guard.Optional(terms, CustomerContractFields.Terms),
            Status = ContractStatus.Active
        };
    }

    public bool IsEffectiveOn(DateOnly date) => Status == ContractStatus.Active && date >= StartDate && date <= EndDate;

    public void Terminate(string reason)
    {
        if (Status != ContractStatus.Active)
            throw new BusinessRuleException(CustomerContractErrors.NotActive);
        Status = ContractStatus.Terminated;
        TerminationReason = Guard.NotEmpty(reason, CustomerContractFields.TerminationReason);
    }
}

/// <summary>A logged contact with a customer (call, e-mail, meeting …): the communication history of Sales &amp; CRM.</summary>
public sealed class CustomerInteraction : AuditableEntity
{
    public Guid CustomerId { get; private set; }
    public Guid? ContactId { get; private set; }
    public InteractionChannel Channel { get; private set; }
    public InteractionDirection Direction { get; private set; }
    public string Subject { get; private set; } = default!;
    public string? Notes { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }

    private CustomerInteraction() { }

    public static CustomerInteraction Log(
        Customer customer, Guid? contactId, InteractionChannel channel, InteractionDirection direction, string subject, string? notes,
        DateTime occurredAtUtc)
    {
        if (contactId.HasValue && customer.Contacts.All(c => c.Id != contactId.Value))
            throw new BusinessRuleException(CustomerInteractionErrors.ContactOfAnotherCustomer);

        return new CustomerInteraction
        {
            CustomerId = customer.Id,
            ContactId = contactId,
            Channel = channel,
            Direction = direction,
            Subject = Guard.NotEmpty(subject, CustomerInteractionFields.Subject),
            Notes = Guard.Optional(notes, CustomerInteractionFields.Notes),
            OccurredAtUtc = occurredAtUtc
        };
    }
}

public static class CustomerContractFields
{
    public static readonly TextField Number = TextField.Of<CustomerContract>(nameof(CustomerContract.Number), FieldLengths.DocumentNumber);
    public static readonly TextField Terms = TextField.Of<CustomerContract>(nameof(CustomerContract.Terms), FieldLengths.LongText);
    public static readonly TextField TerminationReason = TextField.Of<CustomerContract>(nameof(CustomerContract.TerminationReason), FieldLengths.Reason);
    public static readonly Field DiscountRate = Field.Of<CustomerContract>(nameof(CustomerContract.DiscountRate));
}

public static class CustomerInteractionFields
{
    public static readonly TextField Subject = TextField.Of<CustomerInteraction>(nameof(CustomerInteraction.Subject), FieldLengths.Reference);
    public static readonly TextField Notes = TextField.Of<CustomerInteraction>(nameof(CustomerInteraction.Notes), FieldLengths.LongText);
}

public static class CustomerContractErrors
{
    public static readonly Error InvalidPeriod = Error.For<CustomerContract>(nameof(InvalidPeriod), "The end date must not be before the start date.");

    public static readonly Error NotActive = Error.For<CustomerContract>(nameof(NotActive), "The contract is no longer active.");

    public static Error DuplicateNumber(string number) => Error.For<CustomerContract>(nameof(DuplicateNumber), $"Contract {number} already exists.");

    public static readonly Error OverlappingContract = Error.For<CustomerContract>(
        nameof(OverlappingContract), "The customer already has an active contract for part of this period.");
}

public static class CustomerInteractionErrors
{
    public static readonly Error ContactOfAnotherCustomer = Error.For<CustomerInteraction>(
        nameof(ContactOfAnotherCustomer), "The contact does not belong to this customer.");
}
