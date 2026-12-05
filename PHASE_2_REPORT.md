# Shopera — Phase 2 Delivery Report: Domain Model & DDD

## Baseline
- Continued from the Phase 1 working copy, whose source of truth is the user's original `Shopera.zip` (`develop`, HEAD `8f414057afa6db9de8252641a4003f2dfe2c6647`).
- Phase 1's .NET 10 and central package-management foundation is retained.
- No `dotnet restore`, `dotnet build`, API run, or automated tests were executed, as explicitly requested. This is intentional, not a successful-build claim.

## 1. Domain is now framework-independent
- Removed the `Microsoft.Extensions.Identity.Stores` package reference from `Shopera.Domain`.
- Removed `ApplicationUser : IdentityUser` from Domain.
- Added `ShoperaIdentityUser : IdentityUser` under `Shopera.Infrastructure.Identity`.
- Changed `ApplicationDbContext` to `IdentityDbContext<ShoperaIdentityUser>`.
- Removed Identity navigation properties from Cart and Order; the user relationship is configured as an Infrastructure-owned shadow relationship using the existing `UserId` scalar.
- Moved concrete registration/login implementations from Application to Infrastructure.
- Application now exposes identity ports returning application DTOs (`IdentityOperationResultDto`, `LoginResponseDto`, `TokenUserDto`) and no longer references `IdentityResult`, `UserManager`, `SignInManager`, or Identity user types.
- `IJwtService` now accepts a framework-independent token-subject DTO.
- Updated the current EF model snapshot's user CLR type, Cart/CartItem metadata, Order.Status, unique indexes and shadow relationships. Historical migration designer files remain untouched to preserve migration history.
- Snapshot updates were made source-level only; Phase 4 must compare the generated EF model snapshot using the .NET 10 SDK before any migration is created/applied.

## 2. DDD building blocks added
- `Entity<TId>` with identity and a domain-event collection.
- `AggregateRoot<TId>` as the consistency-boundary base.
- `ValueObject` with value equality.
- `DomainException` for invariant violations.
- Immutable `IDomainEvent` contract.
- Value objects:
  - `ProductTitle` (used by Product).
  - `Money` (currency-aware; integration into persisted monetary fields is deferred until the store currency and rounding rules are confirmed).
- Domain events:
  - `ProductStockChangedDomainEvent`
  - `OrderStatusChangedDomainEvent`
  - `InvoiceStatusChangedDomainEvent`

## 3. Aggregate boundaries established

| Business boundary | Aggregate root | Owned entities | Key invariants |
|---|---|---|---|
| Catalog | Product | ProductDetail, ProductImage | Valid title/description/price/stock; unique detail keys and image references within the aggregate; stock changes through methods |
| Catalog taxonomy | Category | Product relationship | Valid normalized name/slug |
| Shopping | Cart | CartItem | User ownership; positive quantity; cart quantity cannot exceed available stock |
| Ordering | Order | OrderDetail | User ownership; purchase-time price snapshot; status transition rules; lines cannot change after payment starts |
| Billing | Invoice | InvoiceDetail | Positive line quantities/prices; immutable financial snapshots; only Pending invoices can be edited/paid/cancelled according to allowed transitions |

- `OrderDetail` and `InvoiceDetail` are now child entities created/changed through their aggregate roots.
- Order and invoice totals are recalculated by their aggregates.
- Order lifecycle: PendingPayment -> Paid -> Processing -> Shipped -> Completed, with cancellation restrictions.
- Invoice lifecycle: Pending -> Paid or Cancelled; paid invoices cannot be cancelled or deleted.
- Pending-only deletion policies were added to Order and Invoice.
- Product, Cart, Order and Invoice state changes are no longer made through public property setters in Application use cases.

## 4. Persistence mapping updates
- Added `Carts` and `CartItems` DbSets to `ApplicationDbContext` (they were referenced by repositories but missing from the context).
- Configured backing fields for aggregate-owned collections.
- Configured restrictive deletion for historical order/invoice product references and order ownership.
- Added model-level unique constraints for one cart per user, one invoice per order, category slug, product detail key per product, and product image URL per product.
- Added optimistic concurrency metadata to Product.Stock.
- Updated the current EF model snapshot to include the Cart/CartItem model, Order.Status, new Identity CLR type and the relevant indexes/relationships.
- No new migration was created or applied in this phase. Schema changes must be generated/reviewed in Phase 4 against the actual database and existing data.

## 5. Application use cases moved behind aggregate methods
- Product create/update now uses Product factory and behavior methods.
- Product detail create/update/delete now passes through Product aggregate methods.
- Cart add/update/remove/clear now passes through Cart aggregate methods.
- Order detail create/update/delete now passes through Order aggregate methods.
- Invoice detail create/update/delete now passes through Invoice aggregate methods.
- Checkout now creates Order and Invoice through their factories, adds lines through aggregate methods, decrements stock through Product behavior, and leaves the invoice Pending (not Paid) until a verified payment flow exists.
- Identity registration/login implementations were moved to Infrastructure; Application contracts no longer leak Identity types.

## 6. Important boundaries intentionally deferred
1. Domain events are collected on entities/aggregates, but dispatch, outbox persistence and transaction-coordinated publication are scheduled for later Application/Infrastructure phases.
2. Application repository interfaces are still entity/CRUD oriented. Phase 3 will narrow ports and introduce use-case/transaction boundaries; repository child-entity contracts can then be retired.
3. `Order.Status` is a new persisted property. A forward-only migration and safe default/backfill must be generated in Phase 4.
4. Unique indexes and max-length/precision/concurrency metadata need reviewed SQL migration scripts in Phase 4. Existing duplicate data must be checked before unique indexes are applied.
5. Checkout currently deducts stock before payment and does not reserve/restore it on payment failure. The invoice is now correctly Pending, but inventory reservation, expiry, compensation and verified payment confirmation are Phase 7/8 work.
6. Invoice Paid transition is a domain operation but must only be invoked by a verified payment-confirmation use case. Authorization and payment-provider verification are addressed in later phases.
7. Currency is not assumed. `Money` is available, but persisted monetary values remain decimals until the authoritative currency and rounding policy are agreed.
8. Category management endpoints, media storage and broader catalog use cases are not part of this domain-model phase.

## 7. Static checks performed (not build/test)
- No ASP.NET Identity types or package references remain in Domain.
- No ASP.NET Identity types remain in Application.
- No `ApplicationUser` CLR references remain outside historical migration designer strings.
- Application code no longer directly assigns protected Product/Cart/Order/Invoice aggregate state properties.
- Current model snapshot references `ShoperaIdentityUser`, includes Cart/CartItem and Order.Status.
- All four projects remain in the solution and target .NET 10 through shared build properties.
- Build/run/test execution deliberately deferred until all phases are complete.

## 8. Next phase

**Phase 3 — Clean Architecture and Application layer**
- Reorganize use cases by business feature.
- Narrow repository ports around aggregate roots.
- Introduce Unit of Work / transaction abstraction.
- Remove direct persistence concerns from Application services.
- Normalize cancellation-token propagation and result/error contracts.
- Register all Application use cases correctly.
- Remove remaining CRUD-shaped child repository usage and make aggregate persistence boundaries explicit.

## Phase 4 dependency
After Phase 3, reconcile the EF Core model snapshot and generate forward-only migrations, compare them with a database backup, and produce SQL scripts for review. Do not apply migrations to production automatically.


## 9. Handoff policy
- Per the user's instruction, Build/Run verification is intentionally postponed until all planned phases are complete. Do not treat the absence of a Build result as an error or as a successful Build.
- No automated tests were created or executed.
- The next work item is Phase 3. Do not move to Phase 4 until Phase 3 is complete.
