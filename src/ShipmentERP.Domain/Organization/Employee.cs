using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Organization;

/// <summary>Employee master record. The single source of truth for people working for the company.</summary>
public sealed class Employee : AuditableEntity
{
    public string EmployeeNumber { get; private set; } = default!;
    public string FirstName { get; private set; } = default!;
    public string LastName { get; private set; } = default!;
    public string Email { get; private set; } = default!;
    public string? Phone { get; private set; }
    public Guid DepartmentId { get; private set; }
    public Guid JobPositionId { get; private set; }
    public DateOnly HireDate { get; private set; }
    public EmploymentStatus Status { get; private set; }

    public string FullName => $"{FirstName} {LastName}";

    private Employee() { }

    public static Employee Hire(
        string employeeNumber, string firstName, string lastName, string email, string? phone,
        Guid departmentId, Guid jobPositionId, DateOnly hireDate) => new()
    {
        EmployeeNumber = Guard.NotEmpty(employeeNumber, "Employee.EmployeeNumber", 20),
        FirstName = Guard.NotEmpty(firstName, "Employee.FirstName", 100),
        LastName = Guard.NotEmpty(lastName, "Employee.LastName", 100),
        Email = Guard.NotEmpty(email, "Employee.Email", 256).ToLowerInvariant(),
        Phone = Guard.Optional(phone, "Employee.Phone", 30),
        DepartmentId = Guard.NotEmpty(departmentId, "Employee.DepartmentId"),
        JobPositionId = Guard.NotEmpty(jobPositionId, "Employee.JobPositionId"),
        HireDate = hireDate,
        Status = EmploymentStatus.Active
    };

    public void Transfer(Guid departmentId, Guid jobPositionId)
    {
        EnsureNotTerminated();
        DepartmentId = Guard.NotEmpty(departmentId, "Employee.DepartmentId");
        JobPositionId = Guard.NotEmpty(jobPositionId, "Employee.JobPositionId");
    }

    public void Terminate()
    {
        EnsureNotTerminated();
        Status = EmploymentStatus.Terminated;
    }

    private void EnsureNotTerminated()
    {
        if (Status == EmploymentStatus.Terminated)
            throw new BusinessRuleException("Employee.Terminated", "Employee is terminated.");
    }
}
