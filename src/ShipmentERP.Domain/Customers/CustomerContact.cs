using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Customers;

public sealed class CustomerContact : Entity
{
    public Guid CustomerId { get; private set; }
    public string FullName { get; private set; } = default!;
    public string Email { get; private set; } = default!;
    public string? Phone { get; private set; }
    public string? JobTitle { get; private set; }
    public bool IsPrimary { get; private set; }

    private CustomerContact() { }

    internal CustomerContact(Guid customerId, string fullName, string email, string? phone, string? jobTitle, bool isPrimary)
    {
        CustomerId = customerId;
        FullName = Guard.NotEmpty(fullName, "Contact.FullName", 150);
        Email = Guard.NotEmpty(email, "Contact.Email", 256).ToLowerInvariant();
        Phone = Guard.Optional(phone, "Contact.Phone", 30);
        JobTitle = Guard.Optional(jobTitle, "Contact.JobTitle", 100);
        IsPrimary = isPrimary;
    }

    internal void SetPrimary(bool isPrimary) => IsPrimary = isPrimary;
}
