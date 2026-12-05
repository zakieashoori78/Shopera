# Shopera Test Architecture & Quality Gates — Phase 7

## Goals

Phase 7 adds an executable test architecture without executing it during this delivery. Build, Run, test execution and database operations remain deferred by the project instruction.

## Test projects

| Project | Test scope | Dependencies |
|---|---|---|
| `Shopera.Domain.UnitTests` | Domain invariants, aggregate behavior, state transitions and domain events | Domain |
| `Shopera.Application.UnitTests` | FluentValidation rules for request DTOs | Application |
| `Shopera.Infrastructure.IntegrationTests` | EF Core SQL Server persistence, transactional Outbox, event delivery, retry/dead-letter behavior | Infrastructure + SQL fixture |
| `Shopera.Api.IntegrationTests` | HTTP status contracts, Problem Details, authentication gates, pagination validation and rate limiting | API + SQL fixture |
| `Shopera.ArchitectureTests` | Clean Architecture assembly dependency rules | All production layers |
| `Shopera.Testing` | Shared disposable SQL Server container fixture and isolated database creation | Infrastructure + Testcontainers |

## Test data and database isolation

Integration tests use the real SQL Server provider through Testcontainers. They do not use EF Core InMemory because that provider does not reproduce relational transactions, SQL translation, `ExecuteUpdate`, constraints or SQL Server behavior.

`SqlServerFixture.CreateDatabaseAsync()` creates a fresh database per test database request and applies the project's existing EF Core migrations. The fixture container is disposed after its owning test fixture.

The container password and JWT values in test fixtures are test-only values. Production secrets must never be copied into test configuration or committed to source control.

## Domain unit-test coverage

Current tests cover:
- Product title/description normalization and price rounding.
- Rejection of invalid product values.
- Stock-change domain events and no-op stock updates.
- Insufficient-stock protection.
- Duplicate product-detail keys.
- Order ownership, purchase-time line snapshots and total calculation.
- Valid and invalid order status transitions.
- Preventing order edits after payment and cancellation after completion.
- Cart ownership, duplicate-line aggregation and available-stock enforcement.

## Application unit-test coverage

Current tests cover:
- Valid product creation request.
- Invalid price, stock and category identifiers.
- Weak passwords and password-confirmation mismatch.
- Missing login credentials.

The Application test suite is deliberately isolated from Infrastructure and does not connect to a database.

## Infrastructure integration-test coverage

Current tests cover:
- Domain event and Outbox row persisted together.
- Domain events cleared after successful persistence.
- Transaction-staged events retained until commit.
- Multiple SaveChanges calls inside a transaction do not duplicate Outbox rows.
- Rollback does not persist aggregate changes or Outbox rows and retains the event on the in-memory aggregate.
- Allow-listed event dispatch and marking an Outbox message processed.
- Unknown event type rejection and dead-letter behavior.

These tests exercise SQL Server-specific features used by the Outbox processor, including `ExecuteUpdateAsync`.

## API integration-test coverage

`ApiTestFixture`:
1. Starts SQL Server through Testcontainers.
2. Creates an isolated database.
3. Applies migrations before starting the API host.
4. Supplies test-only connection string, CORS and JWT settings.
5. Starts the API using `WebApplicationFactory<Program>`.

Current tests cover:
- Invalid product pagination returns HTTP 400 and `application/problem+json`.
- Anonymous product writes are rejected with HTTP 401.
- Missing product returns HTTP 404 Problem Details.
- Login requests are rate-limited and return HTTP 429 Problem Details.

Additional cases to expand in a later quality pass include authenticated Admin/User workflows, cart ownership isolation, checkout idempotency, full order lifecycle, CORS preflight, cancellation, concurrency and Outbox retry exhaustion.

## Architecture rules

Assembly-level tests enforce:
- Domain must not reference Application, Infrastructure or API.
- Application must not reference Infrastructure or API.
- Infrastructure must not reference API.
- API must not take direct dependencies on EF Core or SQL client packages.

These checks complement—not replace—review of project references and namespace-level dependency direction.

## CI quality gates

Workflow: `.github/workflows/quality-gates.yml`

On pushes to `main`, `develop`, or `development`, pull requests and manual dispatch:
1. Install .NET 10.
2. Verify Docker is available.
3. Restore the solution.
4. Build Release configuration.
5. Run unit, SQL Server integration, API integration and architecture tests.
6. Upload TRX and Cobertura coverage artifacts.

The workflow is configured but was not run in this phase.

## Local commands (for the later validation window)

From the repository root:

```powershell
dotnet restore .\Shopera.sln
dotnet build .\Shopera.sln --configuration Release --no-restore
dotnet test .\Shopera.sln --configuration Release --no-build
```

Docker must be running for the SQL Server integration and API integration projects.

Run a single test layer:

```powershell
dotnet test .\Shopera.Domain.UnitTests
dotnet test .\Shopera.Application.UnitTests
dotnet test .\Shopera.Infrastructure.IntegrationTests
dotnet test .\Shopera.Api.IntegrationTests
dotnet test .\Shopera.ArchitectureTests
```

## Coverage policy

Coverage is collected as Cobertura XML and uploaded as a CI artifact. No numeric coverage threshold is enforced yet. A threshold should be introduced only after the first real CI baseline is available and flaky/environment-dependent integration tests are resolved.

Recommended initial targets after baseline:
- Domain: 90% line coverage.
- Application: 80% line coverage.
- Infrastructure and API: 70% line coverage, with integration coverage prioritized over raw line percentage.

## Deferred execution

No `dotnet restore`, `dotnet build`, `dotnet test`, application start, Docker container start, SQL connection or migration execution was performed during Phase 7. Only source/configuration and static structure checks were performed.


## Phase 8 additions

- Domain tests validate checkout request-key rules.
- Architecture metadata test verifies the filtered unique `(UserId, CheckoutRequestKey)` index.
- Infrastructure SQL Server integration tests exercise two Outbox processors concurrently against one message and assert one dispatch.
- API integration tests cover liveness and SQL readiness endpoints.
- Checkout API contract requires `Idempotency-Key`; production integration tests should additionally exercise repeated and concurrent authenticated checkout requests with the same key.
