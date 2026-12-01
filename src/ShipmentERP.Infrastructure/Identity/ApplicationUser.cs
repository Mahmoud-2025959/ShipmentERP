using Microsoft.AspNetCore.Identity;

namespace ShipmentERP.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = default!;

    /// <summary>Link to the HR employee record (single source of truth for personal data).</summary>
    public Guid? EmployeeId { get; set; }

    /// <summary>Used for department-based data access.</summary>
    public Guid? DepartmentId { get; set; }

    public bool IsActive { get; set; } = true;
}
