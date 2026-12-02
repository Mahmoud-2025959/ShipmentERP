using ShipmentERP.Domain.Enums;

namespace ShipmentERP.API.Controllers;

public sealed partial class EmployeesController
{
    public sealed record EmploymentStatusRequest(EmploymentStatus Status);
}
