# Shopera / Shopera — Phase 4 Migration Audit

## Scope and safety

This audit is based on the checked-in EF Core migration source files and the current `ApplicationDbContextModelSnapshot.cs`. No database connection was available or used. No migration was applied, no migration history row was inserted, and no existing migration file was modified or deleted.

## Migration inventory (chronological)

| Migration | Observations |
|---|---|
| `20251211002430_InitialIdentity` | Creates ASP.NET Identity tables. |
| `20260710080404_AddApplicationUser` | Adds `FirstName`, `LastName`, `CreateDate` to `AspNetUsers`. |
| `20260812141809_AddProduct` | Creates `Products` with unbounded `Title` and `Description`. |
| `20260812150346_AddProductDetail` | Creates `ProductDetails` with an accidental self-reference (`ProductDetailId`) and unbounded `Key`/`Value`. |
| `20260812151914_AddProductDetaill` | Removes the accidental self-reference. The historical typo in the migration name is preserved. |
| `20260816143927_AddOrderEntities` | Creates Orders and OrderDetails. The Orders user FK uses cascade delete. The date column is initially named `CreatDate`. |
| `20260817050641_FixOrderCreateDate` | Renames `CreatDate` to `CreateDate`; the historical correction is preserved. |
| `20260824130128_AddInvoiceTables` | Creates Invoices and InvoiceDetails. Invoice->Order and InvoiceDetail->Product use cascade delete; these conflict with the current financial-history retention policy. |
| `20260831140929_cart` | Creates Carts and CartItems. Cart user FK cascades; CartItems->Product restricts. Cart UserId index is non-unique. |

## Model-to-migration gaps found

The current model snapshot/configuration contains model elements that are not represented by the historical migration chain:

1. `Categories` table is absent from the migration chain.
2. `Products.CategoryId` and its FK/index are absent from the migration chain.
3. `ProductImages` table is absent from the migration chain.
4. `Orders.Status` is present in the current domain model/snapshot but absent from the historical `Orders` table migration.
5. `IX_Carts_UserId` is non-unique in the historical migration, while the current model requires one cart per user.
6. `IX_Invoices_OrderId` is non-unique in the historical migration, while the current model requires one invoice per order.
7. `ProductDetails.Key` and `Value` are `nvarchar(max)` historically; current domain limits require bounded columns.
8. Product title/description are `nvarchar(max)` historically; current model requires `nvarchar(200)` and `nvarchar(5000)`.
9. Invoice and Order delete behaviors need alignment with current retention rules.
10. InvoiceDetail->Product historical cascade delete conflicts with preserving financial history.

## Historical migrations deliberately preserved

The following are historical facts, not reasons to rewrite applied migrations:
- The old `ProductDetailId` self-reference is introduced and removed by the next migration.
- `AddProductDetaill` contains a typo in its name.
- `FixOrderCreateDate` corrects the original misspelled column.
- Old FK actions remain in historical migration source. A new forward-only change must reconcile them.

Rewriting applied migrations would make databases at different migration levels diverge and could cause deployment failures.

## Index design correction

A unique SQL Server index on `(ProductId, ImageUrl)` is not valid with `ImageUrl nvarchar(2048)` because the maximum key size is too large. The current model therefore does **not** declare this unique index. Duplicate image references are checked by the Product aggregate, and a future database-level uniqueness requirement should use a persisted hash column or a shorter normalized key with collision-safe verification.

## Review-only SQL artifacts

- `scripts/database/phase4/00_preflight_read_only.sql`: read-only inventory, data-length, duplicate, value and FK-action checks.
- `scripts/database/phase4/01_forward_schema_alignment_review_only.sql`: transactional forward-only SQL draft. It refuses truncation/duplicate-risk data, adds missing schema elements and aligns selected FK actions.

The forward script is intentionally **not** an EF migration and does not update `__EFMigrationsHistory`. It must not be run on production as-is. First run preflight against a restored backup/staging copy, inspect all result sets, agree any data cleanup, then generate the authoritative EF migration using the .NET 10 SDK and compare its SQL output with the review draft.

## Database state remains unknown

The repository describes the intended migration chain; it does not prove which migrations have been applied to any real database. Before deployment, inspect `dbo.__EFMigrationsHistory` and the actual SQL Server schema. Never infer applied state from the source folder alone.


## Phase 5 forward migration

`20261103000100_AddOutboxMessages` was added after the Phase 4 audit. It creates the transactional Outbox table, processing indexes and retry-count check constraint. Its migration designer target model and the current model snapshot include the Outbox entity. EF tooling and SQL generation remain deferred until the final validation phase.
