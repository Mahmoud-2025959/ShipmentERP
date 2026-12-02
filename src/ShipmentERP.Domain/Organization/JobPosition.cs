using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Organization;

public sealed class JobPosition : AuditableEntity
{
    public Guid DepartmentId { get; private set; }
    public string Title { get; private set; } = default!;

    private JobPosition() { }

    public static JobPosition Create(Guid departmentId, string title) => new()
    {
        DepartmentId = Guard.NotEmpty(departmentId, JobPositionFields.DepartmentId),
        Title = Guard.NotEmpty(title, JobPositionFields.Title)
    };
}
