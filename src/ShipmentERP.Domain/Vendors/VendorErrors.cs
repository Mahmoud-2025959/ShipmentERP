using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Vendors;

public static class VendorErrors
{
    public static Error NotApproved(string code) => Error.For<Vendor>(nameof(NotApproved), $"Vendor {code} is not approved.");

    public static Error DuplicateCode(string code) => Error.For<Vendor>(nameof(DuplicateCode), $"Vendor code {code} already exists.");
}
