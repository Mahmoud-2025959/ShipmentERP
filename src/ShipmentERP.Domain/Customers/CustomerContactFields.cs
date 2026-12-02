using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Customers;

/// <summary>Field names and sizes of <see cref="CustomerContact"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class CustomerContactFields
{
    public static readonly TextField FullName = TextField.Of<CustomerContact>(nameof(CustomerContact.FullName), FieldLengths.PersonName);
    public static readonly TextField Email = TextField.Of<CustomerContact>(nameof(CustomerContact.Email), FieldLengths.Email);
    public static readonly TextField Phone = TextField.Of<CustomerContact>(nameof(CustomerContact.Phone), FieldLengths.Phone);
    public static readonly TextField JobTitle = TextField.Of<CustomerContact>(nameof(CustomerContact.JobTitle), FieldLengths.ShortName);
}
