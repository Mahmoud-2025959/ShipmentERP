using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Organization;

/// <summary>Field names and sizes of <see cref="JobPosition"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class JobPositionFields
{
    public static readonly Field DepartmentId = Field.Of<JobPosition>(nameof(JobPosition.DepartmentId));
    public static readonly TextField Title = TextField.Of<JobPosition>(nameof(JobPosition.Title), FieldLengths.ShortName);
}
