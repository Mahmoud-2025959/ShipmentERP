using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Procurement;

/// <summary>
/// Procurement scores a vendor after a job (1 = poor … 5 = excellent). Feeds vendor selection and the vendor dashboard.
/// </summary>
public sealed class VendorEvaluation : AuditableEntity
{
    public const int MinScore = 1;
    public const int MaxScore = 5;
    private const int ScoreCount = 3;
    private const int OverallDecimals = 2;

    public Guid VendorId { get; private set; }
    /// <summary>The job evaluated, when the evaluation is about one purchase order.</summary>
    public Guid? PurchaseOrderId { get; private set; }
    public DateOnly EvaluatedOn { get; private set; }
    public int OnTimeScore { get; private set; }
    public int QualityScore { get; private set; }
    public int CommunicationScore { get; private set; }
    public string? Comment { get; private set; }

    public decimal OverallScore => CombineScores(OnTimeScore, QualityScore, CommunicationScore);

    /// <summary>The overall score: the plain average of the three criteria (also used for averages over many evaluations).</summary>
    public static decimal CombineScores(decimal onTime, decimal quality, decimal communication) =>
        Math.Round((onTime + quality + communication) / ScoreCount, OverallDecimals);

    private VendorEvaluation() { }

    /// <param name="order">The job evaluated; null for a general (periodic) evaluation.</param>
    public static VendorEvaluation Record(
        Guid vendorId, PurchaseOrder? order, DateOnly evaluatedOn, int onTimeScore, int qualityScore, int communicationScore, string? comment)
    {
        if (order is not null)
        {
            if (order.VendorId != vendorId)
                throw new BusinessRuleException(VendorEvaluationErrors.OrderOfAnotherVendor);
            if (order.Status != PurchaseOrderStatus.Approved)
                throw new BusinessRuleException(VendorEvaluationErrors.OrderNotApproved);
        }

        return new VendorEvaluation
        {
            VendorId = Guard.NotEmpty(vendorId, VendorEvaluationFields.VendorId),
            PurchaseOrderId = order?.Id,
            EvaluatedOn = evaluatedOn,
            OnTimeScore = Guard.InRange(onTimeScore, MinScore, MaxScore, VendorEvaluationFields.OnTimeScore),
            QualityScore = Guard.InRange(qualityScore, MinScore, MaxScore, VendorEvaluationFields.QualityScore),
            CommunicationScore = Guard.InRange(communicationScore, MinScore, MaxScore, VendorEvaluationFields.CommunicationScore),
            Comment = Guard.Optional(comment, VendorEvaluationFields.Comment)
        };
    }
}

public static class VendorEvaluationFields
{
    public static readonly Field VendorId = Field.Of<VendorEvaluation>(nameof(VendorEvaluation.VendorId));
    public static readonly Field OnTimeScore = Field.Of<VendorEvaluation>(nameof(VendorEvaluation.OnTimeScore));
    public static readonly Field QualityScore = Field.Of<VendorEvaluation>(nameof(VendorEvaluation.QualityScore));
    public static readonly Field CommunicationScore = Field.Of<VendorEvaluation>(nameof(VendorEvaluation.CommunicationScore));
    public static readonly TextField Comment = TextField.Of<VendorEvaluation>(nameof(VendorEvaluation.Comment), FieldLengths.Description);
}

public static class VendorEvaluationErrors
{
    public static readonly Error OrderOfAnotherVendor = Error.For<VendorEvaluation>(
        nameof(OrderOfAnotherVendor), "The purchase order belongs to a different vendor.");

    public static readonly Error OrderNotApproved = Error.For<VendorEvaluation>(
        nameof(OrderNotApproved), "Only an approved purchase order (a job the vendor actually did) can be evaluated.");

    public static readonly Error AlreadyEvaluated = Error.For<VendorEvaluation>(
        nameof(AlreadyEvaluated), "This purchase order has already been evaluated.");
}
