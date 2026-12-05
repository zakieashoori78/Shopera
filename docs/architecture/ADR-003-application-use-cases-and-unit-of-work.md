# ADR-003: Feature-oriented Application layer and Unit of Work

- **Status:** Accepted
- **Date:** 2026-11-03

## Context

Application services previously depended on CRUD repositories for aggregate roots and child entities. Repository implementations called `SaveChangesAsync` independently, so a workflow spanning Product, Cart, Order and Invoice could persist partially completed state. Application services also lacked consistent request cancellation propagation.

## Decision

1. Organize Application use cases and their contracts by business feature: Catalog, Shopping, Checkout, Ordering, Billing and Identity/Authentication.
2. Keep Application independent of EF Core and `ApplicationDbContext`.
3. Expose repositories only for aggregate roots: Product, Cart, Order and Invoice.
4. Remove child-entity repositories. Child reads and writes are performed through their aggregate roots.
5. Repositories stage tracked changes; they do not commit them.
6. Introduce `IUnitOfWork` as the Application persistence boundary and implement it in Infrastructure.
7. Expose a transaction abstraction through `IUnitOfWorkTransaction`; Application does not reference EF transaction types.
8. Propagate `CancellationToken` from HTTP actions through Application contracts and EF queries/commits.
9. Map known domain and validation failures to safe RFC-style Problem Details at the API boundary; unexpected exceptions return a generic 500 response and are logged.
10. Keep API as the composition root: it invokes Application and Infrastructure registration extensions.

## Checkout transaction

Checkout now starts one database transaction, validates the cart and stock, creates the Order and purchase-time lines, saves once to obtain the generated Order ID while the transaction remains open, creates the pending Invoice and lines, clears the Cart, saves again, and commits. Any exception triggers rollback. This prevents a partial order/invoice/cart write within the database transaction.

## Consequences

- Single-aggregate commands commit once through `IUnitOfWork.SaveChangesAsync`.
- Cross-aggregate checkout uses an explicit transaction through an Application-owned abstraction.
- EF Core is isolated to Infrastructure repositories and UnitOfWork.
- Domain events remain collected by aggregates but are not yet dispatched. Reliable post-commit publication and Outbox persistence are reserved for a later phase so events cannot be published before a transaction commits.
- Build/run/test verification remains intentionally deferred until all project phases are complete, per user instruction.
