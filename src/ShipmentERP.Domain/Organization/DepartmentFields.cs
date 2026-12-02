using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Organization;

/// <summary>Field names and sizes of <see cref="Department"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class DepartmentFields
{
    public static readonly Field CompanyId = Field.Of<Department>(nameof(Department.CompanyId));
    public static readonly TextField Code = TextField.Of<Department>(nameof(Department.Code), FieldLengths.Code);
    public static readonly TextField Name = TextField.Of<Department>(nameof(Department.Name), FieldLengths.ShortName);
}
