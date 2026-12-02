using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Administration;
using ShipmentERP.Infrastructure.Persistence.Outbox;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable(Tables.AuditLogs, Schemas.Audit);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).UseIdentityColumn();
        b.Property(x => x.UserId).HasMaxLength(AuditLogFields.UserId.MaxLength);
        b.Property(x => x.UserName).HasMaxLength(AuditLogFields.UserName.MaxLength);
        b.Property(x => x.EntityName).HasMaxLength(AuditLogFields.EntityName.MaxLength).IsRequired();
        b.Property(x => x.EntityId).HasMaxLength(AuditLogFields.EntityId.MaxLength).IsRequired();
        b.Property(x => x.OldValues).HasColumnType(Sql.NVarCharMax);
        b.Property(x => x.NewValues).HasColumnType(Sql.NVarCharMax);
        b.Property(x => x.ChangedColumns).HasMaxLength(AuditLogFields.ChangedColumns.MaxLength);
        b.Property(x => x.TraceId).HasMaxLength(AuditLogFields.TraceId.MaxLength);

        b.HasIndex(x => new { x.EntityName, x.EntityId });
        b.HasIndex(x => x.TimestampUtc);
        b.HasIndex(x => x.UserId);
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> b)
    {
        b.ToTable(Tables.OutboxMessages, Schemas.Outbox);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Type).HasMaxLength(OutboxMessage.TypeMaxLength).IsRequired();
        b.Property(x => x.Content).HasColumnType(Sql.NVarCharMax).IsRequired();
        b.Property(x => x.Error).HasColumnType(Sql.NVarCharMax);

        // The processor polls unprocessed messages in order.
        b.HasIndex(x => new { x.ProcessedOnUtc, x.OccurredOnUtc });
    }
}
