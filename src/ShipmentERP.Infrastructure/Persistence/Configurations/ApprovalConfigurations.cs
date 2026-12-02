using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class ApprovalPolicyConfiguration : IEntityTypeConfiguration<ApprovalPolicy>
{
    public void Configure(EntityTypeBuilder<ApprovalPolicy> b)
    {
        b.ToTable(Tables.ApprovalPolicies, Schemas.Approvals, t =>
            t.HasCheckConstraint(ConstraintNames.ApprovalPoliciesRange, Sql.Or(
                Sql.IsNull(Sql.Column(nameof(ApprovalPolicy.MaxAmount))),
                Sql.GreaterThan(Sql.Column(nameof(ApprovalPolicy.MaxAmount)), Sql.Column(nameof(ApprovalPolicy.MinAmount))))));

        b.Property(x => x.Name).HasMaxLength(ApprovalPolicyFields.Name.MaxLength).IsRequired();
        b.Property(x => x.RequiredRole).HasMaxLength(ApprovalPolicyFields.RequiredRole.MaxLength).IsRequired();

        b.HasIndex(x => new { x.DocumentType, x.IsActive, x.MinAmount });
        b.HasOne<Department>().WithMany().HasForeignKey(x => x.ApproverDepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ApprovalRequestConfiguration : IEntityTypeConfiguration<ApprovalRequest>
{
    public void Configure(EntityTypeBuilder<ApprovalRequest> b)
    {
        b.ToTable(Tables.ApprovalRequests, Schemas.Approvals);
        b.Property(x => x.DocumentNumber).HasMaxLength(ApprovalRequestFields.DocumentNumber.MaxLength).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(ApprovalRequestFields.Currency.MaxLength).IsFixedLength().IsRequired();
        b.Property(x => x.RequiredRole).HasMaxLength(ApprovalRequestFields.RequiredRole.MaxLength).IsRequired();
        b.Property(x => x.DecisionComment).HasMaxLength(ApprovalRequestFields.DecisionComment.MaxLength);

        b.HasIndex(x => new { x.Status, x.RequiredRole });                 // "my pending approvals"
        b.HasIndex(x => new { x.DocumentType, x.DocumentId }, ConstraintNames.ApprovalRequestsDocument);

        // A document can only have one pending approval at a time.
        b.HasIndex(x => new { x.DocumentType, x.DocumentId }, ConstraintNames.ApprovalRequestsPendingPerDocument)
            .IsUnique()
            .HasFilter(Sql.Equal(Sql.Column(nameof(ApprovalRequest.Status)), Sql.EnumValue(ApprovalStatus.Pending)));

        b.HasOne<ApprovalPolicy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.History).WithOne().HasForeignKey(h => h.ApprovalRequestId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ApprovalHistoryConfiguration : IEntityTypeConfiguration<ApprovalHistory>
{
    public void Configure(EntityTypeBuilder<ApprovalHistory> b)
    {
        b.ToTable(Tables.ApprovalHistory, Schemas.Approvals);
        b.Property(x => x.Comment).HasMaxLength(ApprovalHistoryFields.Comment.MaxLength);
        b.HasIndex(x => new { x.ApprovalRequestId, x.OccurredAtUtc });
    }
}
