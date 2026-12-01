using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Domain.Approvals;

/// <summary>
/// Configurable approval rule: documents of a type whose amount falls in [MinAmount, MaxAmount)
/// must be approved by a user holding <see cref="RequiredRole"/> (optionally within a department).
/// Policies are data, not code — changing approval rules needs no deployment.
/// </summary>
public sealed class ApprovalPolicy : AuditableEntity
{
    public string Name { get; private set; } = default!;
    public ApprovableDocumentType DocumentType { get; private set; }
    public decimal MinAmount { get; private set; }
    public decimal? MaxAmount { get; private set; }
    public string RequiredRole { get; private set; } = default!;
    public Guid? ApproverDepartmentId { get; private set; }
    public bool IsActive { get; private set; }

    private ApprovalPolicy() { }

    public static ApprovalPolicy Create(
        string name, ApprovableDocumentType documentType, decimal minAmount, decimal? maxAmount,
        string requiredRole, Guid? approverDepartmentId = null)
    {
        Guard.NotNegative(minAmount, "ApprovalPolicy.MinAmount");
        if (maxAmount.HasValue && maxAmount.Value <= minAmount)
            throw new BusinessRuleException("Validation.ApprovalPolicy.MaxAmount", "Max amount must be greater than min amount.");

        return new ApprovalPolicy
        {
            Name = Guard.NotEmpty(name, "ApprovalPolicy.Name", 150),
            DocumentType = documentType,
            MinAmount = minAmount,
            MaxAmount = maxAmount,
            RequiredRole = Guard.NotEmpty(requiredRole, "ApprovalPolicy.RequiredRole", 100),
            ApproverDepartmentId = approverDepartmentId,
            IsActive = true
        };
    }

    public bool Matches(ApprovableDocumentType documentType, decimal amount) =>
        IsActive &&
        DocumentType == documentType &&
        amount >= MinAmount &&
        (MaxAmount is null || amount < MaxAmount.Value);

    public void Deactivate() => IsActive = false;
}
