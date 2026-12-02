using ShipmentERP.Domain.Common;

namespace ShipmentERP.Domain.Approvals;

/// <summary>Field names and sizes of <see cref="ApprovalHistory"/>; shared by the domain guards, EF Core configuration and API validators.</summary>
public static class ApprovalHistoryFields
{
    public static readonly TextField Comment = TextField.Of<ApprovalHistory>(nameof(ApprovalHistory.Comment), FieldLengths.LongText);
}
