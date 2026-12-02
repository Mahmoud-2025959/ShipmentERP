using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Customers;

public static class CustomerErrors
{
    public static readonly Error DuplicateContact = Error.For<Customer>(
        nameof(DuplicateContact), "A contact with this email already exists.");

    public static readonly Error Inactive = Error.For<Customer>(
        nameof(Inactive), "Customer is inactive.");

    public static Error DuplicateCode(string code) => Error.For<Customer>(
        nameof(DuplicateCode), $"Customer code {code} already exists.");
}
