using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Domain.Administration;
using ShipmentERP.Domain.Approvals;
using ShipmentERP.Domain.Common;
using ShipmentERP.Domain.Enums;
using ShipmentERP.Domain.Shipments;
using ShipmentERP.Infrastructure.Persistence.Outbox;
using ShipmentERP.Domain.Notifications;
using ShipmentERP.Domain.Warehousing;

namespace ShipmentERP.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Runs right before every SaveChanges, inside the same transaction:
/// 1. stamps Created/Updated metadata,
/// 2. writes an AuditLog row per changed business record,
/// 3. moves raised domain events into the outbox table.
/// Business code never has to remember to audit or publish anything.
/// </summary>
public sealed class AuditAndOutboxInterceptor : SaveChangesInterceptor
{
    // History tables are already an audit trail of their parent; auditing them again only adds noise.
    /// <summary>Actor recorded for changes made without a signed-in user (seeding, background jobs).</summary>
    private const string SystemActor = "system";
    private const string ChangedColumnsSeparator = ",";
    private const char OwnedPropertySeparator = '.';

    private static readonly HashSet<Type> NotAudited = new() { typeof(ShipmentTracking), typeof(ApprovalHistory), typeof(Notification), typeof(InventoryMovement) };

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public AuditAndOutboxInterceptor(ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is not null) BeforeSave(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null) BeforeSave(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void BeforeSave(DbContext context)
    {
        context.ChangeTracker.DetectChanges();

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var actor = _currentUser.UserName ?? _currentUser.UserId?.ToString() ?? SystemActor;

        var entries = context.ChangeTracker.Entries<Entity>().ToList();

        StampAuditableEntities(entries, nowUtc, actor);
        var auditLogs = BuildAuditLogs(entries, nowUtc);
        var outboxMessages = CollectDomainEvents(entries, nowUtc);

        context.Set<AuditLog>().AddRange(auditLogs);
        context.Set<OutboxMessage>().AddRange(outboxMessages);
    }

    private static void StampAuditableEntities(IEnumerable<EntityEntry<Entity>> entries, DateTime nowUtc, string actor)
    {
        foreach (var entry in entries.Where(e => e.Entity is AuditableEntity))
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(nameof(AuditableEntity.CreatedAtUtc)).CurrentValue = nowUtc;
                entry.Property(nameof(AuditableEntity.CreatedBy)).CurrentValue = actor;
            }
            else if (entry.State == EntityState.Modified || HasChangedOwnedValues(entry))
            {
                entry.Property(nameof(AuditableEntity.UpdatedAtUtc)).CurrentValue = nowUtc;
                entry.Property(nameof(AuditableEntity.UpdatedBy)).CurrentValue = actor;
            }
        }
    }

    private List<AuditLog> BuildAuditLogs(IEnumerable<EntityEntry<Entity>> entries, DateTime nowUtc)
    {
        var logs = new List<AuditLog>();
        var userId = _currentUser.UserId?.ToString();
        var userName = _currentUser.UserName;
        var traceId = Activity.Current?.TraceId.ToString();

        foreach (var entry in entries)
        {
            if (NotAudited.Contains(entry.Metadata.ClrType)) continue;

            var action = entry.State switch
            {
                EntityState.Added => AuditAction.Created,
                EntityState.Deleted => AuditAction.Deleted,
                EntityState.Modified => AuditAction.Updated,
                _ => (AuditAction?)null
            };
            if (action is null) continue;

            var oldValues = new Dictionary<string, object?>();
            var newValues = new Dictionary<string, object?>();
            var changed = new List<string>();

            foreach (var (name, property) in FlattenProperties(entry))
            {
                if (property.Metadata.IsPrimaryKey() && name.Contains(OwnedPropertySeparator)) continue; // owned type shadow key

                switch (action)
                {
                    case AuditAction.Created:
                        newValues[name] = property.CurrentValue;
                        break;
                    case AuditAction.Deleted:
                        oldValues[name] = property.OriginalValue;
                        break;
                    case AuditAction.Updated when property.IsModified && !Equals(property.OriginalValue, property.CurrentValue):
                        oldValues[name] = property.OriginalValue;
                        newValues[name] = property.CurrentValue;
                        changed.Add(name);
                        break;
                }
            }

            if (action == AuditAction.Updated && changed.Count == 0) continue;

            logs.Add(new AuditLog(
                nowUtc, userId, userName, action.Value,
                entry.Metadata.ClrType.Name,
                entry.Entity.Id.ToString(),
                oldValues.Count == 0 ? null : JsonSerializer.Serialize(oldValues, JsonOptions),
                newValues.Count == 0 ? null : JsonSerializer.Serialize(newValues, JsonOptions),
                changed.Count == 0 ? null : string.Join(ChangedColumnsSeparator, changed),
                traceId));
        }

        return logs;
    }

    /// <summary>Own scalar properties plus owned value objects flattened as "Origin.City".</summary>
    private static IEnumerable<(string Name, PropertyEntry Property)> FlattenProperties(EntityEntry entry)
    {
        foreach (var property in entry.Properties)
            yield return (property.Metadata.Name, property);

        foreach (var reference in entry.References)
        {
            var target = reference.TargetEntry;
            if (target is null || !target.Metadata.IsOwned()) continue;

            foreach (var property in target.Properties)
            {
                if (property.Metadata.IsShadowProperty()) continue;
                yield return ($"{reference.Metadata.Name}{OwnedPropertySeparator}{property.Metadata.Name}", property);
            }
        }
    }

    private static bool HasChangedOwnedValues(EntityEntry entry) =>
        entry.References.Any(r =>
            r.TargetEntry is not null &&
            r.TargetEntry.Metadata.IsOwned() &&
            r.TargetEntry.State is EntityState.Added or EntityState.Modified);

    private static List<OutboxMessage> CollectDomainEvents(IEnumerable<EntityEntry<Entity>> entries, DateTime nowUtc)
    {
        var messages = new List<OutboxMessage>();

        foreach (var entity in entries.Select(e => e.Entity))
        {
            foreach (var domainEvent in entity.DomainEvents)
            {
                var type = domainEvent.GetType();
                messages.Add(new OutboxMessage
                {
                    Id = domainEvent.EventId,
                    Type = type.AssemblyQualifiedName ?? type.FullName!,
                    Content = JsonSerializer.Serialize(domainEvent, type, JsonOptions),
                    OccurredOnUtc = nowUtc
                });
            }

            entity.ClearDomainEvents();
        }

        return messages;
    }
}
