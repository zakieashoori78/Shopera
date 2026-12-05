# ADR-004: Persistence mapping and migration safety

- **Status:** Accepted for the current modular monolith
- **Date:** 2026-11-03

## Context

The EF Core model was concentrated in `ApplicationDbContext`, while the historical migration chain did not fully represent the current Domain model. Some historical FK actions also conflicted with the requirement to preserve financial/order history.

## Decision

1. Keep EF Core, SQL Server and Identity mapping exclusively in Infrastructure.
2. Use `IEntityTypeConfiguration<T>` classes and assembly scanning for all business entity mappings.
3. Preserve historical migrations; schema corrections are forward-only.
4. Use explicit bounded columns, decimal precision, delete behaviors, indexes and check constraints.
5. Treat the current migration chain as evidence of historical schema only; never infer actual production migration state without querying `__EFMigrationsHistory`.
6. Do not create or apply a migration until the .NET 10 EF model differ can verify the current model snapshot.
7. Keep SQL scripts review-only until compared with generated EF migration SQL and validated against a restored backup.

## Consequences

- Mapping is easier to review and the DbContext is smaller.
- The current model includes schema changes that require a forward migration.
- Duplicate and overlength legacy data must be inspected before unique indexes or bounded-column alterations.
- `ProductImages.ImageUrl` cannot be part of a SQL Server unique index at nvarchar(2048); aggregate-level duplicate prevention remains, with database-level uniqueness deferred to a hash-based design if needed.
- No production database is modified by source changes in this phase.
