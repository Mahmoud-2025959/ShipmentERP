using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Domain.Customers;

/// <summary>Customer master record, owned by Sales &amp; CRM. Other modules reference it by Id only.</summary>
public sealed class Customer : AuditableEntity
{
    public const int MinPaymentTermsDays = 0;
    public const int MaxPaymentTermsDays = 365;

    private readonly List<CustomerContact> _contacts = new();

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? TaxNumber { get; private set; }
    public string Email { get; private set; } = default!;
    public string? Phone { get; private set; }
    public Address BillingAddress { get; private set; } = default!;
    public decimal CreditLimit { get; private set; }
    public int PaymentTermsDays { get; private set; }
    public bool IsActive { get; private set; }

    public IReadOnlyCollection<CustomerContact> Contacts => _contacts.AsReadOnly();

    private Customer() { }

    public static Customer Create(
        string code, string name, string email, string? phone, Address billingAddress,
        decimal creditLimit = 0, int paymentTermsDays = 30, string? taxNumber = null)
    {
        if (paymentTermsDays is < MinPaymentTermsDays or > MaxPaymentTermsDays)
            throw new BusinessRuleException(ValidationErrors.OutOfRange(
                CustomerFields.PaymentTermsDays.Name, MinPaymentTermsDays, MaxPaymentTermsDays));

        var customer = new Customer
        {
            Code = Guard.NotEmpty(code, CustomerFields.Code).ToUpperInvariant(),
            Name = Guard.NotEmpty(name, CustomerFields.Name),
            Email = Guard.NotEmpty(email, CustomerFields.Email).ToLowerInvariant(),
            Phone = Guard.Optional(phone, CustomerFields.Phone),
            BillingAddress = Guard.NotNull(billingAddress, CustomerFields.BillingAddress),
            CreditLimit = Guard.NotNegative(creditLimit, CustomerFields.CreditLimit),
            PaymentTermsDays = paymentTermsDays,
            TaxNumber = Guard.Optional(taxNumber, CustomerFields.TaxNumber),
            IsActive = true
        };

        customer.Raise(new CustomerCreated(customer.Id, customer.Code, customer.Name));
        return customer;
    }

    public void UpdateDetails(string name, string email, string? phone, Address billingAddress)
    {
        Name = Guard.NotEmpty(name, CustomerFields.Name);
        Email = Guard.NotEmpty(email, CustomerFields.Email).ToLowerInvariant();
        Phone = Guard.Optional(phone, CustomerFields.Phone);
        BillingAddress = billingAddress;
    }

    public CustomerContact AddContact(string fullName, string email, string? phone, string? jobTitle, bool isPrimary)
    {
        if (_contacts.Any(c => c.Email.Equals(email.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new BusinessRuleException(CustomerErrors.DuplicateContact);

        if (isPrimary || _contacts.Count == 0)
        {
            foreach (var c in _contacts) c.SetPrimary(false);
            isPrimary = true;
        }

        var contact = new CustomerContact(Id, fullName, email, phone, jobTitle, isPrimary);
        _contacts.Add(contact);
        return contact;
    }

    public void EnsureCanTrade()
    {
        if (!IsActive)
            throw new BusinessRuleException(CustomerErrors.Inactive);
    }

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
