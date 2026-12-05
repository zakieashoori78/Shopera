# Transactional Outbox — Operations Guide

## Configuration

The API reads the `Outbox` section from configuration. Defaults in `OutboxProcessingOptions` are:

| Setting | Default | Meaning |
|---|---:|---|
| `BatchSize` | 25 | Maximum messages claimed per polling cycle |
| `PollingIntervalSeconds` | 5 | Idle/error polling delay |
| `MaxRetryCount` | 10 | Attempts before dead-lettering |
| `LeaseDurationSeconds` | 60 | Claim lease; expired claims can be recovered |
| `BaseRetryDelaySeconds` | 5 | Initial retry delay |
| `MaxRetryDelaySeconds` | 3600 | Maximum exponential-backoff delay |

Do not set the lease shorter than the expected duration of a handler. If handlers may take longer, increase the lease or implement lease renewal before enabling long-running work.

## Deployment order

1. Back up the database and deploy the new application package.
2. Apply migration `20261103000100_AddOutboxMessages` through the normal controlled EF migration process.
3. Verify `dbo.OutboxMessages` and its indexes/check constraint exist.
4. Start the API/worker.
5. Monitor pending and dead-letter rows.

The application intentionally does not call `Database.Migrate()` automatically at startup.

## Delivery semantics

- A domain event is persisted with its aggregate changes.
- A background worker claims a message with a unique lock token and lease.
- Successful handler completion sets `ProcessedOnUtc`.
- Failure increments `RetryCount`, records a bounded error string, releases the lease and schedules exponential backoff.
- After the configured maximum retry count, `DeadLetteredOnUtc` is set and the message stops automatic retries.
- An expired lock is reclaimable by another worker instance.

The worker is **at-least-once**. Handlers must be idempotent before they perform external side effects. Do not use a non-idempotent email/payment/webhook handler without an inbox/deduplication design.

## Inspecting queue state (read-only)

```sql
SELECT
    COUNT_BIG(*) AS TotalMessages,
    SUM(CASE WHEN ProcessedOnUtc IS NULL AND DeadLetteredOnUtc IS NULL THEN 1 ELSE 0 END) AS PendingMessages,
    SUM(CASE WHEN ProcessedOnUtc IS NOT NULL THEN 1 ELSE 0 END) AS ProcessedMessages,
    SUM(CASE WHEN DeadLetteredOnUtc IS NOT NULL THEN 1 ELSE 0 END) AS DeadLetteredMessages,
    MIN(CASE WHEN ProcessedOnUtc IS NULL AND DeadLetteredOnUtc IS NULL THEN OccurredOnUtc END) AS OldestPendingUtc
FROM dbo.OutboxMessages;

SELECT TOP (100)
    Id, EventType, OccurredOnUtc, AvailableOnUtc, RetryCount,
    LockedUntilUtc, ProcessedOnUtc, DeadLetteredOnUtc, LastError
FROM dbo.OutboxMessages
ORDER BY OccurredOnUtc DESC;
```

## Dead-letter policy

Dead-letter messages are retained for diagnosis. Do not delete or reset them blindly. Inspect the cause, deploy a handler/configuration fix, then design an audited requeue operation that preserves the original message identity and records who/when requeued it. A production requeue endpoint or administrative command is intentionally outside this phase.

## Current handlers

The phase registers structured logging handlers for:
- `OrderStatusChangedDomainEvent`
- `InvoiceStatusChangedDomainEvent`
- `ProductStockChangedDomainEvent`

These are observability handlers only. They prove the dispatch path but do not send emails, call payment providers, or invoke external APIs.
