using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Vendors;

/// <summary>Field names and sizes of <see cref="Vendor"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class VendorFields
{
    public static readonly TextField Code = TextField.Of<Vendor>(nameof(Vendor.Code), FieldLengths.Code);
    public static readonly TextField Name = TextField.Of<Vendor>(nameof(Vendor.Name), FieldLengths.Name);
    public static readonly TextField Email = TextField.Of<Vendor>(nameof(Vendor.Email), FieldLengths.Email);
    public static readonly TextField Phone = TextField.Of<Vendor>(nameof(Vendor.Phone), FieldLengths.Phone);
    public static readonly TextField TaxNumber = TextField.Of<Vendor>(nameof(Vendor.TaxNumber), FieldLengths.TaxNumber);
    public static readonly TextField BlockReason = TextField.Of<Vendor>(nameof(Vendor.BlockReason), FieldLengths.Reason);
    public static readonly Field Address = Field.Of<Vendor>(nameof(Vendor.Address));
}
