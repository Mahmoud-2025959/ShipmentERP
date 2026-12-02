using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentERP.Domain.Notifications;

namespace ShipmentERP.Infrastructure.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable(Tables.Notifications, Schemas.Notifications);
        b.Property(x => x.Recipient).HasMaxLength(NotificationFields.Recipient.MaxLength).IsRequired();
        b.Property(x => x.Subject).HasMaxLength(NotificationFields.Subject.MaxLength).IsRequired();
        b.Property(x => x.Body).HasMaxLength(NotificationFields.Body.MaxLength).IsRequired();
        b.Property(x => x.LastError).HasMaxLength(NotificationFields.LastError.MaxLength);
        b.Ignore(x => x.CanRetry);

        b.HasIndex(x => new { x.SourceEventId, x.Recipient }).IsUnique();   // idempotent per event and recipient
        b.HasIndex(x => new { x.Status, x.CreatedAtUtc });                  // dispatcher queue
        b.HasIndex(x => new { x.CustomerId, x.CreatedAtUtc });              // customer communication history
        b.HasIndex(x => x.RelatedEntityId);
    }
}
