using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Organization;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class ApprovalPolicyConfiguration : IEntityTypeConfiguration<ApprovalPolicy>
{
    public void Configure(EntityTypeBuilder<ApprovalPolicy> b)
    {
        b.ToTable("ApprovalPolicies", Schemas.Approvals, t =>
            t.HasCheckConstraint("CK_ApprovalPolicies_Range", "[MaxAmount] IS NULL OR [MaxAmount] > [MinAmount]"));
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.RequiredRole).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.DocumentType, x.IsActive, x.MinAmount });
        b.HasOne<Department>().WithMany().HasForeignKey(x => x.ApproverDepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ApprovalRequestConfiguration : IEntityTypeConfiguration<ApprovalRequest>
{
    public void Configure(EntityTypeBuilder<ApprovalRequest> b)
    {
        b.ToTable("ApprovalRequests", Schemas.Approvals);
        b.Property(x => x.DocumentNumber).HasMaxLength(30).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        b.Property(x => x.RequiredRole).HasMaxLength(100).IsRequired();
        b.Property(x => x.DecisionComment).HasMaxLength(1000);
        b.HasIndex(x => new { x.Status, x.RequiredRole });                 // "my pending approvals"
        b.HasIndex(x => new { x.DocumentType, x.DocumentId }, "IX_ApprovalRequests_Document");
        // A document can only have one pending approval at a time.
        b.HasIndex(x => new { x.DocumentType, x.DocumentId }, "UX_ApprovalRequests_PendingPerDocument")
            .IsUnique().HasFilter("[Status] = 1");
        b.HasOne<ApprovalPolicy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.History).WithOne().HasForeignKey(h => h.ApprovalRequestId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(x => x.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ApprovalHistoryConfiguration : IEntityTypeConfiguration<ApprovalHistory>
{
    public void Configure(EntityTypeBuilder<ApprovalHistory> b)
    {
        b.ToTable("ApprovalHistory", Schemas.Approvals);
        b.Property(x => x.Comment).HasMaxLength(1000);
        b.HasIndex(x => new { x.ApprovalRequestId, x.OccurredAtUtc });
    }
}
