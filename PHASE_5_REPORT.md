# Shopera — Phase 5 Delivery Report: Domain Events & Transactional Outbox

## Baseline and execution policy

- Baseline: complete Phase 4 output `Shopera_Phase4_Persistence.zip`.
- Target remains `.NET 10`; EF Core package line remains `10.0.14`.
- No `dotnet restore`, `dotnet build`, application run, automated test, SQL execution, or database connection was performed, per the project instruction to defer validation until all phases are complete.
- Phase 4 changes and historical migration files were retained.

## 1. Domain event contracts

Added Application contracts:
- `IDomainEventHandler<TDomainEvent>`
- `IDomainEventDispatcher`
- `IOutboxMessageProcessor`

Domain remains independent: the Domain event records and `Entity<TId>` event collection were not coupled to Infrastructure or messaging libraries.

## 2. Atomic event capture

`ApplicationDbContext` now overrides synchronous and asynchronous SaveChanges paths:
- Collects events from tracked `Entity<int>` instances.
- Serializes each event into a durable `OutboxMessage`.
- Adds outbox rows to the same DbContext save and active database transaction as the aggregate changes.
- For implicit saves, clears only the captured events after EF successfully commits.
- For explicit Unit of Work transactions, retains event instances until `CommitAsync` succeeds; staged-event tracking prevents duplicate outbox inserts across multiple SaveChanges calls in one transaction.
- On SaveChanges failure, detaches newly staged outbox rows and retains the original events.
- On rollback/disposal, detaches outbox rows that were rolled back and retains the domain events. The failed request scope must be disposed, not reused.

In the checkout flow, the first save and the second save occur inside the existing Unit of Work transaction. The worker cannot see those outbox rows until the transaction commits, and the aggregate events are not cleared until that commit succeeds.

## 3. Outbox persistence and migration

Added:
- `OutboxMessage` persistence entity.
- `OutboxMessageConfiguration`.
- `20261103000100_AddOutboxMessages` forward EF migration and its target-model designer.
- Updated `ApplicationDbContextModelSnapshot`.

The table contains event type/payload, occurrence and availability timestamps, processing/dead-letter timestamps, lease token/expiry, retry count and last error. Indexes support polling/claiming and lock ownership. A non-negative retry-count check constraint is included.

The migration source, designer target model and snapshot were authored at source level; EF tooling was not run to regenerate or validate them. They must be compared with EF Core 10-generated SQL during the final validation phase.

## 4. Dispatch and safe deserialization

- Added an explicit `DomainEventTypeRegistry` allow-list for the three existing event types.
- The worker never resolves arbitrary CLR types from database content.
- Added `DomainEventDispatcher`, which resolves strongly typed handlers through DI and awaits each handler.
- Missing handlers cause processing failure/retry rather than silently acknowledging the message.

## 5. Background processing

Added:
- `OutboxMessageProcessor`
- `OutboxBackgroundService`
- `OutboxProcessingOptions`
- Structured logging handlers for order status, invoice status and product stock changes.

Claiming uses conditional database updates and a unique lock token with a time-limited lease. Expired leases can be reclaimed after a worker crash. Failed messages use exponential backoff and move to a dead-letter state after the configured retry limit.

Configuration is wired from the API's `Outbox` appsettings section. The application does not automatically apply database migrations at startup.

## 6. Delivery semantics and limitations

Delivery is **at least once**, not exactly once. A crash after a handler performs a side effect but before the outbox row is marked processed can cause redelivery. Future handlers that call external systems must be idempotent and should use an inbox/deduplication key based on the outbox message ID.

Current handlers only emit structured logs. No email, payment, webhook, or external broker integration was added.

Dead-letter inspection is documented. A production requeue endpoint/administrative workflow is intentionally deferred so messages cannot be replayed without audit controls.

## 7. Static source checks

Source-level checks were performed for:
- XML validity and central package version management.
- `.NET 10` target preservation.
- C# delimiter balance.
- No EF Core/SQL Server dependency leaks into Domain or Application.
- DbContext outbox capture, DI registrations, event allow-list, migration and snapshot markers.
- Preservation of Phase 4 historical migration source files.

These checks do not replace compiler, EF model-differ, SQL Server or runtime validation.

## 8. Next phase

**Phase 6 — Application/API reliability and cross-cutting concerns**
- Centralized exception/problem-details handling.
- Validation pipeline consistency.
- Request correlation and structured observability.
- Consistent API response and pagination contracts.
- Authorization and resource ownership review.
- Rate limiting and security hardening where appropriate.

Build, tests, migration script generation and database validation remain deferred until all planned phases are complete.
