namespace Shopera.Infrastructure.Persistence.Outbox;

/// <summary>
/// Durable envelope for a domain event. It is inserted in the same DbContext
/// save/transaction as the aggregate changes that raised the event.
/// </summary>
public sealed class OutboxMessage
{
    private OutboxMessage() { } // EF Core

    public Guid Id { get; private set; }
    public string EventType { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public DateTime OccurredOnUtc { get; private set; }
    public DateTime AvailableOnUtc { get; private set; }
    public DateTime? ProcessedOnUtc { get; private set; }
    public DateTime? DeadLetteredOnUtc { get; private set; }
    public DateTime? LockedUntilUtc { get; private set; }
    public Guid? LockId { get; private set; }
    public int RetryCount { get; private set; }
    public string? LastError { get; private set; }

    public static OutboxMessage Create(string eventType, string payload, DateTime occurredOnUtc)
    {
        if (string.IsNullOrWhiteSpace(eventType))
            throw new ArgumentException("Event type is required.", nameof(eventType));
        if (string.IsNullOrWhiteSpace(payload))
            throw new ArgumentException("Event payload is required.", nameof(payload));

        var occurred = occurredOnUtc.Kind switch
        {
            DateTimeKind.Utc => occurredOnUtc,
            DateTimeKind.Local => occurredOnUtc.ToUniversalTime(),
            _ => DateTime.SpecifyKind(occurredOnUtc, DateTimeKind.Utc)
        };

        return new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            Payload = payload,
            OccurredOnUtc = occurred,
            AvailableOnUtc = occurred
        };
    }
}
