# Persistence Model — Phase 4

## EF Core configuration strategy

`ApplicationDbContext` now delegates entity mapping to public `IEntityTypeConfiguration<T>` classes in `Shopera.Infrastructure.Persistence.Configurations`. `OnModelCreating` calls `base.OnModelCreating` first and then `ApplyConfigurationsFromAssembly`.

This keeps SQL Server/EF Core concerns in Infrastructure and makes table, column, index, relationship, delete behavior, default and check-constraint decisions independently reviewable.

## Aggregate persistence mapping

| Aggregate | Root table | Child tables | Delete policy |
|---|---|---|---|
| Product | Products | ProductDetails, ProductImages | Product deletion cascades to owned catalog children; referenced products cannot be deleted while historical order lines exist. |
| Category | Categories | Products reference Category optionally | Category deletion is restricted while products reference it. |
| Cart | Carts | CartItems | Cart deletion cascades to its items; product deletion is restricted while a cart references it. |
| Order | Orders | OrderDetails | Order deletion cascades to its lines; product deletion is restricted while order history references it. |
| Invoice | Invoices | InvoiceDetails | Invoice deletion cascades to lines; Order/Product deletion is restricted to preserve billing history. |

## Constraints and indexes

- Product title max 200; description max 5000; price positive; stock non-negative; stock is an EF concurrency token.
- Product detail key max 100 and value max 1000; unique `(ProductId, Key)` index.
- Product image URL max 2048; non-unique `ProductId` index. A unique index over `(ProductId, ImageUrl)` is deliberately omitted because it exceeds SQL Server index-key limits.
- Category name max 150; slug max 180; unique slug index.
- One Cart per Identity user: unique `Carts.UserId`.
- One Invoice per Order: unique `Invoices.OrderId`.
- Order status integer range 1–6; invoice status integer range 1–3.
- Positive quantities and prices are protected by database check constraints as well as domain methods.
- Monetary values use `decimal(18,2)`.

## Concurrency

`Product.Stock` is configured as an EF Core concurrency token. A concurrent update that changes stock after a product was loaded must result in an optimistic concurrency failure rather than silently overwriting another checkout's stock update. The Application layer must translate `DbUpdateConcurrencyException` into a stable conflict response (covered in later API/error-handling work).

## Transaction and persistence boundary

Repositories stage aggregate changes; Unit of Work owns `SaveChangesAsync` and transaction commit/rollback. The checkout workflow must use one scoped `ApplicationDbContext` and one Unit of Work instance. Cross-aggregate checkout writes must not be split across independently-created contexts.

## Schema status

The EF model is ahead of the historical migration chain in several places. See `MIGRATION_AUDIT.md`. No automatic schema update is enabled in Infrastructure initialization. The scripts under `scripts/database/phase4` are review artifacts only and must be reconciled with a generated EF migration before deployment.
