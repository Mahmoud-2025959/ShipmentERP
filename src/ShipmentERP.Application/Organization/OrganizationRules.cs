using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Application.Organization;

/// <summary>Checks that need the database (uniqueness, references) shared by the HR commands.</summary>
internal static class OrganizationRules
{
    private const string Area = nameof(Organization);

    public static Error DuplicateDepartmentCode(string code) =>
        Error.For(Area, nameof(DuplicateDepartmentCode), $"Department code {code} already exists.");

    public static Error DuplicateEmployeeNumber(string number) =>
        Error.For(Area, nameof(DuplicateEmployeeNumber), $"Employee number {number} already exists.");

    public static Error DuplicateEmployeeEmail(string email) =>
        Error.For(Area, nameof(DuplicateEmployeeEmail), $"An employee with e-mail {email} already exists.");

    public static readonly Error PositionOfAnotherDepartment =
        Error.For(Area, nameof(PositionOfAnotherDepartment), "The job position belongs to a different department.");

    public static readonly Error AlreadyADriver =
        Error.For(Area, nameof(AlreadyADriver), "This employee is already registered as a driver.");

    /// <summary>The department must exist and be active, and the position must belong to it.</summary>
    public static async Task EnsurePlacementAsync(this IApplicationDbContext db, Guid departmentId, Guid jobPositionId, CancellationToken ct)
    {
        var department = await db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == departmentId, ct)
            ?? throw NotFoundException.For<Department>(departmentId);
        if (!department.IsActive)
            throw new BusinessRuleException(DepartmentErrors.Inactive);

        var position = await db.JobPositions.AsNoTracking().FirstOrDefaultAsync(p => p.Id == jobPositionId, ct)
            ?? throw NotFoundException.For<JobPosition>(jobPositionId);
        if (position.DepartmentId != departmentId)
            throw new BusinessRuleException(PositionOfAnotherDepartment);
    }
}
