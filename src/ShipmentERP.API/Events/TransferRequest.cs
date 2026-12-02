namespace ShipmentERP.API.Controllers;

public sealed partial class EmployeesController
{
    public sealed record TransferRequest(Guid DepartmentId, Guid JobPositionId);
}
