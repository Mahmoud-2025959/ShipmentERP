namespace ShipmentERP.API.Controllers;

public sealed partial class ApprovalPoliciesController
{
    public sealed record UpdateApprovalPolicyRequest(
        string Name, decimal MinAmount, decimal? MaxAmount, string RequiredRole, Guid? ApproverDepartmentId, bool IsActive);
}
