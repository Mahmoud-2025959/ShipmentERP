using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Organization;

/// <summary>Employee master record. The single source of truth for people working for the company.</summary>
public sealed class Employee : AuditableEntity
{
    /// <summary>Separator between first and last name in <see cref="FullName"/>.</summary>
    public const string NameSeparator = " ";

    public string EmployeeNumber { get; private set; } = default!;
    public string FirstName { get; private set; } = default!;
    public string LastName { get; private set; } = default!;
    public string Email { get; private set; } = default!;
    public string? Phone { get; private set; }
    public Guid DepartmentId { get; private set; }
    public Guid JobPositionId { get; private set; }
    public DateOnly HireDate { get; private set; }
    public EmploymentStatus Status { get; private set; }

    public string FullName => string.Join(NameSeparator, FirstName, LastName);

    private Employee() { }

    public static Employee Hire(
        string employeeNumber, string firstName, string lastName, string email, string? phone,
        Guid departmentId, Guid jobPositionId, DateOnly hireDate) => new()
    {
        EmployeeNumber = Guard.NotEmpty(employeeNumber, EmployeeFields.EmployeeNumber),
        FirstName = Guard.NotEmpty(firstName, EmployeeFields.FirstName),
        LastName = Guard.NotEmpty(lastName, EmployeeFields.LastName),
        Email = Guard.NotEmpty(email, EmployeeFields.Email).ToLowerInvariant(),
        Phone = Guard.Optional(phone, EmployeeFields.Phone),
        DepartmentId = Guard.NotEmpty(departmentId, EmployeeFields.DepartmentId),
        JobPositionId = Guard.NotEmpty(jobPositionId, EmployeeFields.JobPositionId),
        HireDate = hireDate,
        Status = EmploymentStatus.Active
    };

    public void Transfer(Guid departmentId, Guid jobPositionId)
    {
        EnsureNotTerminated();
        DepartmentId = Guard.NotEmpty(departmentId, EmployeeFields.DepartmentId);
        JobPositionId = Guard.NotEmpty(jobPositionId, EmployeeFields.JobPositionId);
    }

    /// <summary>Leave (OnLeave), return from leave (Active) or termination (Terminated). A terminated employee stays terminated.</summary>
    public void ChangeStatus(EmploymentStatus status)
    {
        EnsureNotTerminated();
        Status = status;
    }

    public void Terminate()
    {
        EnsureNotTerminated();
        Status = EmploymentStatus.Terminated;
    }

    private void EnsureNotTerminated()
    {
        if (Status == EmploymentStatus.Terminated)
            throw new BusinessRuleException(EmployeeErrors.Terminated);
    }
}
