namespace ShipmentERP.Infrastructure.Persistence.Outbox;

/// <summary>
/// A domain event stored in the same transaction as the business change (transactional outbox).
/// A background processor publishes it afterwards, so downstream modules never miss an event
/// and never react to a change that was rolled back.
/// </summary>
public sealed class OutboxMessage
{
    public const int TypeMaxLength = 500;

    public Guid Id { get; set; }
    public string Type { get; set; } = default!;
    public string Content { get; set; } = default!;
    public DateTime OccurredOnUtc { get; set; }
    public DateTime? ProcessedOnUtc { get; set; }
    public int Attempts { get; set; }
    public string? Error { get; set; }
}
