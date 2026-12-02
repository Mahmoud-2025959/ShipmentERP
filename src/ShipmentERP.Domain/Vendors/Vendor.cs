using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Events;
using ShipmentERP.Domain.ValueObjects;

namespace ShipmentERP.Domain.Vendors;

/// <summary>Vendor / partner master record, owned by Vendor &amp; Partner Management.</summary>
public sealed class Vendor : AuditableEntity
{
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public VendorType Type { get; private set; }
    public VendorStatus Status { get; private set; }
    public string Email { get; private set; } = default!;
    public string? Phone { get; private set; }
    public string? TaxNumber { get; private set; }
    public Address Address { get; private set; } = default!;
    public string? BlockReason { get; private set; }

    private Vendor() { }

    public static Vendor Register(string code, string name, VendorType type, string email, string? phone, Address address, string? taxNumber = null)
    {
        var vendor = new Vendor
        {
            Code = Guard.NotEmpty(code, VendorFields.Code).ToUpperInvariant(),
            Name = Guard.NotEmpty(name, VendorFields.Name),
            Type = type,
            Status = VendorStatus.PendingApproval,
            Email = Guard.NotEmpty(email, VendorFields.Email).ToLowerInvariant(),
            Phone = Guard.Optional(phone, VendorFields.Phone),
            TaxNumber = Guard.Optional(taxNumber, VendorFields.TaxNumber),
            Address = Guard.NotNull(address, VendorFields.Address)
        };

        vendor.Raise(new VendorRegistered(vendor.Id, vendor.Code, vendor.Type));
        return vendor;
    }

    public void Approve()
    {
        if (Status == VendorStatus.Approved) return;
        Status = VendorStatus.Approved;
        BlockReason = null;
    }

    public void Block(string reason)
    {
        Status = VendorStatus.Blocked;
        BlockReason = Guard.NotEmpty(reason, VendorFields.BlockReason);
    }

    public bool IsCarrier => Type == VendorType.Carrier;

    public void EnsureCanReceiveOrders()
    {
        if (Status != VendorStatus.Approved)
            throw new BusinessRuleException(VendorErrors.NotApproved(Code));
    }
}

