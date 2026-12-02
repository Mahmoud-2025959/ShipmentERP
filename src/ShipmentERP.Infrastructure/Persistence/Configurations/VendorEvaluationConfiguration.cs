using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Procurement;
using ShipmentERP.Domain.Vendors;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class VendorEvaluationConfiguration : IEntityTypeConfiguration<VendorEvaluation>
{
    public void Configure(EntityTypeBuilder<VendorEvaluation> b)
    {
        var min = Sql.Value(VendorEvaluation.MinScore);
        var max = Sql.Value(VendorEvaluation.MaxScore);

        b.ToTable(Tables.VendorEvaluations, Schemas.Procurement, t =>
            t.HasCheckConstraint(ConstraintNames.VendorEvaluationsScores, Sql.And(
                Sql.Between(Sql.Column(nameof(VendorEvaluation.OnTimeScore)), min, max),
                Sql.Between(Sql.Column(nameof(VendorEvaluation.QualityScore)), min, max),
                Sql.Between(Sql.Column(nameof(VendorEvaluation.CommunicationScore)), min, max))));

        b.Property(x => x.Comment).HasMaxLength(VendorEvaluationFields.Comment.MaxLength);
        b.Ignore(x => x.OverallScore);

        b.HasIndex(x => new { x.VendorId, x.EvaluatedOn });   // vendor dashboard / evaluation history

        // A purchase order is evaluated at most once.
        b.HasIndex(x => x.PurchaseOrderId, ConstraintNames.VendorEvaluationsPerPurchaseOrder)
            .IsUnique()
            .HasFilter(Sql.IsNotNull(Sql.Column(nameof(VendorEvaluation.PurchaseOrderId))));

        b.HasOne<Vendor>().WithMany().HasForeignKey(x => x.VendorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PurchaseOrder>().WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
    }
}
