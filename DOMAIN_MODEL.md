# Shopera Domain Model

## Architectural style
Shopera remains a modular monolith. Domain boundaries are modeled in one Domain assembly; deployment boundaries are not split into microservices.

## Bounded contexts / business capabilities

### Catalog
- `Product` is the aggregate root.
- `ProductDetail` and `ProductImage` are Product-owned child entities.
- `Category` is a separate aggregate root.
- Product stock and catalog information are changed through behavior methods.

### Shopping
- `Cart` is the aggregate root.
- `CartItem` is a Cart-owned child entity.
- The Cart aggregate stores the user identifier, not an ASP.NET Identity navigation.

### Ordering
- `Order` is the aggregate root.
- `OrderDetail` is an immutable purchase-time line (modifiable only while the order is pending payment).
- Order status transitions are explicit and domain-validated.

### Billing
- `Invoice` is a separate aggregate root referencing an Order by identifier/navigation.
- `InvoiceDetail` stores financial line snapshots.
- Invoice status transitions are explicit; Paid invoices cannot be cancelled/deleted.

### Identity and Access
- Identity is not part of the Domain assembly.
- `ShoperaIdentityUser`, ASP.NET Identity, password hashing, lockout and token implementation live in Infrastructure.
- Application communicates through framework-independent service contracts and DTOs.

## Aggregate invariants

| Aggregate | Invariants |
|---|---|
| Product | Title and description required; title <= 200; description <= 5000; price > 0; stock >= 0; stock changes raise a domain event; product detail keys are unique per product |
| Category | Name and slug required; slug normalized to lowercase |
| Cart | Must have a user ID; product ID and quantity positive; total requested quantity cannot exceed available stock |
| Order | Must have user ID; order lines require positive product ID, quantity and unit price; line snapshots are retained; edits only while PendingPayment |
| Invoice | Requires order ID; amount cannot be negative; lines require positive product ID, quantity and unit price; edits only while Pending |

## Domain event handling
Domain entities collect immutable domain events. Dispatch is intentionally not coupled to entity methods. A later Infrastructure/Application phase will dispatch events at the successful persistence boundary and decide whether an Outbox is warranted.

## Persistence notes
EF Core maps aggregate collections through backing fields. The model snapshot has been updated for the current model shape. Forward-only database migration scripts are reserved for Phase 4; no existing migration was deleted or rewritten.
