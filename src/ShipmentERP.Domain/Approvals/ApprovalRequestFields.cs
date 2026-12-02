using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Approvals;

/// <summary>Field names and sizes of <see cref="ApprovalRequest"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class ApprovalRequestFields
{
    public static readonly Field DocumentId = Field.Of<ApprovalRequest>(nameof(ApprovalRequest.DocumentId));
    public static readonly TextField DocumentNumber = TextField.Of<ApprovalRequest>(nameof(ApprovalRequest.DocumentNumber), FieldLengths.DocumentNumber);
    public static readonly TextField Currency = TextField.Of<ApprovalRequest>(nameof(ApprovalRequest.Currency), FieldLengths.CurrencyCode);
    public static readonly TextField RequiredRole = TextField.Of<ApprovalRequest>(nameof(ApprovalRequest.RequiredRole), FieldLengths.RoleName);
    public static readonly TextField DecisionComment = TextField.Of<ApprovalRequest>(nameof(ApprovalRequest.DecisionComment), FieldLengths.LongText);
}
