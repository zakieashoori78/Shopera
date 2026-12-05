# ADR-005: Domain events and transactional Outbox

- **Status:** Accepted
- **Date:** 2026-11-03
- **Scope:** Shopera modular monolith, .NET 10, EF Core 10, SQL Server

## Context

Aggregates already raise immutable domain events for order status, invoice status and product stock changes. Directly invoking handlers from domain methods or before a database commit could publish facts about changes that later roll back. Publishing after commit alone creates a crash window in which data is committed but the event is lost.

## Decision

1. Domain entities only record events; they do not depend on Application or Infrastructure.
2. `ApplicationDbContext` collects events from tracked `Entity<int>` instances and serializes them into `OutboxMessages` during the same `SaveChanges` operation.
3. The outbox insert shares the same database transaction as aggregate writes. With an explicit Unit of Work transaction, messages are invisible to the polling worker until commit.
4. For implicit SaveChanges transactions, domain events are cleared after EF successfully commits the save. For an explicit Unit of Work transaction, event instances and outbox rows are tracked as staged and are cleared only after `CommitAsync` succeeds. Multiple SaveChanges calls inside the same transaction do not enqueue the same event twice.
5. On a failed SaveChanges, newly staged outbox rows are detached and the domain events remain available. On explicit rollback/disposal, staged outbox entities are detached and domain events are retained; the failed request scope must be disposed rather than reused.
6. A hosted background worker claims rows using an atomic conditional update and a time-limited lease. Expired leases can be reclaimed after worker failure.
7. Event deserialization uses an explicit type allow-list. CLR type names from database rows are never passed to `Type.GetType`.
8. Handlers are resolved through DI and invoked sequentially. A message is marked processed only after all its handlers complete successfully.
9. Failed messages use exponential backoff and are moved to a dead-letter state after the configured maximum retry count.
10. Delivery is **at least once**, not exactly once. A process crash after a handler side effect but before marking the message processed can cause redelivery. Any handler that performs an external or non-idempotent action must implement idempotency (for example, a consumer inbox/deduplication key based on `OutboxMessage.Id`).
11. No handler may assume it is called before the originating transaction commits.

## Consequences

- Aggregate persistence and event recording are atomic.
- External systems are not called inside the aggregate transaction.
- Delivery is asynchronous and eventually consistent.
- Operational monitoring must include pending age, retry counts, and dead-letter volume.
- Adding a new event requires adding its type to `DomainEventTypeRegistry` and registering at least one handler before deployment.
