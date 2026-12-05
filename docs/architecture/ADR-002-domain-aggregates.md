# ADR-002: Domain aggregate boundaries

- **Status:** Accepted for the current modular-monolith design
- **Date:** 2026-11-02

## Context

The original model exposed mutable EF entities and allowed Application services to update individual order/invoice/cart/product rows without consistently enforcing business invariants.

## Decision

Use aggregate roots as consistency boundaries:

1. Product owns ProductDetail and ProductImage.
2. Cart owns CartItem.
3. Order owns OrderDetail.
4. Invoice owns InvoiceDetail.
5. Category is an independent catalog aggregate.
6. ASP.NET Identity is an Infrastructure concern. Domain stores only the user identifier on Cart and Order.

Changes to aggregate-owned child entities must be performed through the root. Cross-aggregate workflows are orchestrated by Application use cases and will receive a transaction boundary in Phase 3/4.

## Consequences

- Aggregate properties and child collections are encapsulated; EF Core maps collections through backing fields.
- Order and invoice lines retain purchase-time price snapshots.
- Status changes are explicit methods and emit domain events.
- Domain has no ASP.NET Core Identity dependency.
- EF Core migrations must be reconciled in Phase 4; existing migration files are preserved.
- Domain event dispatch and an Outbox are not part of this ADR and will be decided when transaction/persistence boundaries are implemented.
