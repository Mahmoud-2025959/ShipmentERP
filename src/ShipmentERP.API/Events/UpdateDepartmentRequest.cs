namespace ShipmentERP.API.Controllers;

public sealed partial class DepartmentsController
{
    public sealed record UpdateDepartmentRequest(string Name, bool IsActive);
}
