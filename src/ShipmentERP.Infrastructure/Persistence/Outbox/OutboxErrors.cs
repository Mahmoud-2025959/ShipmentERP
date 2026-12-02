namespace ShipmentERP.Infrastructure.Persistence.Outbox;

/// <summary>Failure messages written to <see cref="OutboxMessage.Error"/> and the log.</summary>
internal static class OutboxErrors
{
    public static string UnknownEventType(string type) => $"Unknown event type '{type}'.";

    public static string CannotDeserialize(Guid messageId) => $"Could not deserialize outbox message {messageId}.";
}
