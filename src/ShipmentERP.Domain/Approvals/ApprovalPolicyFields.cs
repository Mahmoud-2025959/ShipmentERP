using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Approvals;

/// <summary>Field names and sizes of <see cref="ApprovalPolicy"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class ApprovalPolicyFields
{
    public static readonly TextField Name = TextField.Of<ApprovalPolicy>(nameof(ApprovalPolicy.Name), FieldLengths.PolicyName);
    public static readonly TextField RequiredRole = TextField.Of<ApprovalPolicy>(nameof(ApprovalPolicy.RequiredRole), FieldLengths.RoleName);
    public static readonly Field MinAmount = Field.Of<ApprovalPolicy>(nameof(ApprovalPolicy.MinAmount));
}
