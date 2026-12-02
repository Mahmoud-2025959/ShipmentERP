using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Organization;

/// <summary>Field names and sizes of <see cref="Employee"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class EmployeeFields
{
    public static readonly TextField EmployeeNumber = TextField.Of<Employee>(nameof(Employee.EmployeeNumber), FieldLengths.Code);
    public static readonly TextField FirstName = TextField.Of<Employee>(nameof(Employee.FirstName), FieldLengths.ShortName);
    public static readonly TextField LastName = TextField.Of<Employee>(nameof(Employee.LastName), FieldLengths.ShortName);
    public static readonly TextField Email = TextField.Of<Employee>(nameof(Employee.Email), FieldLengths.Email);
    public static readonly TextField Phone = TextField.Of<Employee>(nameof(Employee.Phone), FieldLengths.Phone);
    public static readonly Field DepartmentId = Field.Of<Employee>(nameof(Employee.DepartmentId));
    public static readonly Field JobPositionId = Field.Of<Employee>(nameof(Employee.JobPositionId));
}
