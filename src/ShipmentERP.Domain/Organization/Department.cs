using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Organization;

public sealed class Department : AuditableEntity
{
    public Guid CompanyId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public bool IsActive { get; private set; }

    private Department() { }

    public static Department Create(Guid companyId, string code, string name) => new()
    {
        CompanyId = Guard.NotEmpty(companyId, DepartmentFields.CompanyId),
        Code = Guard.NotEmpty(code, DepartmentFields.Code).ToUpperInvariant(),
        Name = Guard.NotEmpty(name, DepartmentFields.Name),
        IsActive = true
    };

    public void Rename(string name) => Name = Guard.NotEmpty(name, DepartmentFields.Name);

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
