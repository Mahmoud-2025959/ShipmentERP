using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Organization;

/// <summary>Field names and sizes of <see cref="Driver"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class DriverFields
{
    public static readonly Field EmployeeId = Field.Of<Driver>(nameof(Driver.EmployeeId));
    public static readonly Field CarrierVendorId = Field.Of<Driver>(nameof(Driver.CarrierVendorId));
    public static readonly TextField ExternalName = TextField.Of<Driver>(nameof(Driver.ExternalName), FieldLengths.PersonName);
    public static readonly TextField ExternalPhone = TextField.Of<Driver>(nameof(Driver.ExternalPhone), FieldLengths.Phone);
    public static readonly TextField LicenseNumber = TextField.Of<Driver>(nameof(Driver.LicenseNumber), FieldLengths.LicenseNumber);
}
