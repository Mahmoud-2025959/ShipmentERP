using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Customers;

/// <summary>Field names and sizes of <see cref="Customer"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class CustomerFields
{
    public static readonly TextField Code = TextField.Of<Customer>(nameof(Customer.Code), FieldLengths.Code);
    public static readonly TextField Name = TextField.Of<Customer>(nameof(Customer.Name), FieldLengths.Name);
    public static readonly TextField Email = TextField.Of<Customer>(nameof(Customer.Email), FieldLengths.Email);
    public static readonly TextField Phone = TextField.Of<Customer>(nameof(Customer.Phone), FieldLengths.Phone);
    public static readonly TextField TaxNumber = TextField.Of<Customer>(nameof(Customer.TaxNumber), FieldLengths.TaxNumber);
    public static readonly Field BillingAddress = Field.Of<Customer>(nameof(Customer.BillingAddress));
    public static readonly Field CreditLimit = Field.Of<Customer>(nameof(Customer.CreditLimit));
    public static readonly Field PaymentTermsDays = Field.Of<Customer>(nameof(Customer.PaymentTermsDays));
}
