# Shopera — Phase 7 Delivery Report: Test Architecture & Quality Gates

## Baseline and execution policy

- Baseline: complete Phase 6 Shopera source archive.
- Target framework remains .NET 10.
- All test projects and CI configuration were authored but intentionally not executed.
- No `dotnet restore`, `dotnet build`, `dotnet test`, application run, Docker startup, SQL connection or migration execution was performed.

## 1. Test solution structure

Added six projects and registered them in `Shopera.sln`:

1. `Shopera.Testing` — shared Testcontainers SQL Server fixture.
2. `Shopera.Domain.UnitTests` — aggregate invariants and domain event tests.
3. `Shopera.Application.UnitTests` — request DTO validation tests.
4. `Shopera.Infrastructure.IntegrationTests` — SQL Server persistence and Outbox integration tests.
5. `Shopera.Api.IntegrationTests` — HTTP contract and middleware tests.
6. `Shopera.ArchitectureTests` — assembly dependency direction tests.

## 2. Domain unit tests

Added tests for:
- Product normalization, price rounding and invalid-value rejection.
- Stock changes and domain event creation.
- Insufficient stock and duplicate product-detail protection.
- Cart owner validation, duplicate line aggregation and stock boundaries.
- Order ownership, order line snapshots and total calculation.
- Order state transitions, event creation, and post-payment edit restrictions.
- Cancellation restrictions after shipment/completion.

## 3. Application unit tests

Added validator tests for:
- Valid product creation.
- Invalid product price, stock and category.
- Weak registration password and mismatched confirmation.
- Missing login credentials.

These tests reference Application only and do not require a database.

## 4. SQL Server integration tests

Added a reusable `SqlServerFixture` based on Testcontainers. It starts a disposable SQL Server container and creates a fresh database for each database request. Existing EF Core migrations are applied by the fixture when the tests eventually run.

Added Outbox persistence tests for:
- Atomic aggregate + Outbox persistence.
- Clearing domain events after successful save.
- Retaining domain events until the outer transaction commits.
- Preventing duplicate Outbox rows across multiple `SaveChanges` calls in one transaction.
- Rollback behavior: no aggregate or Outbox persistence, with the in-memory event retained.

Added Outbox processor tests for:
- Dispatching an allow-listed domain event and marking the message processed.
- Rejecting an event type outside the explicit allow-list and dead-lettering it at the configured retry limit.

## 5. API integration tests

Added `ApiTestFixture` using `WebApplicationFactory<Program>` and the shared SQL Server fixture. The fixture applies migrations before starting the API host and supplies test-only connection, JWT and CORS settings.

Added HTTP contract tests for:
- Invalid product pagination → HTTP 400 Problem Details.
- Anonymous product write → HTTP 401.
- Missing product → HTTP 404 Problem Details.
- Login rate limit → HTTP 429 Problem Details.

Exposed the API entry point with a public partial `Program` declaration for WebApplicationFactory.

## 6. Architecture tests

Added assembly dependency rules:
- Domain cannot reference Application, Infrastructure or API.
- Application cannot reference Infrastructure or API.
- Infrastructure cannot reference API.
- API must not take direct EF Core or SQL client assembly dependencies.

These checks are intended to protect the current Clean Architecture direction.

## 7. CI and quality gates

Added `.github/workflows/quality-gates.yml`:
- Runs on pushes to `main`, `develop`, `development`, pull requests and manual dispatch.
- Installs .NET 10.
- Verifies Docker availability.
- Restores and builds the solution.
- Runs all unit, integration and architecture test projects.
- Collects Cobertura coverage and TRX test results.
- Uploads results as a GitHub Actions artifact.

No coverage threshold is enforced yet. A threshold should be set after the first successful CI baseline.

## 8. Package management

Added test packages to central package management in `Directory.Packages.props`:
- Microsoft.NET.Test.Sdk
- xunit
- xunit.runner.visualstudio
- coverlet.collector
- Microsoft.AspNetCore.Mvc.Testing
- Testcontainers.MsSql

No inline package versions were added to project files.

## 9. Static verification performed

Source-only checks were performed for:
- XML syntax of project and central package files.
- Solution project registration and configuration block placement.
- Central package-version references.
- Presence of expected test projects and test source files.
- C# delimiter balance.
- CI workflow and test strategy documentation presence.
- Production target framework consistency.

These checks do not prove compiler correctness or test success.

## 10. Known execution prerequisites and limitations

- Docker must be available for Testcontainers-based SQL Server tests.
- GitHub-hosted Ubuntu runners provide Docker; local execution requires Docker Desktop or another compatible Docker Engine.
- The first CI run may expose compilation or environment issues that cannot be ruled out without running the suite.
- API integration tests use a dedicated test database and test-only JWT configuration.
- SQL Server databases are isolated per test request and remain inside the disposable container until fixture teardown.
- Current API test coverage is a foundation, not a complete end-to-end test of every user/admin/checkout workflow.
- Test fixture and package versions have not been restore-verified.

## 11. Next phase

**Phase 8 — Final Integration Readiness & Deployment Hardening**
- Review the complete solution and all phase changes.
- Expand API workflow tests for registration/login, Admin/User role paths, cart ownership, checkout and idempotency.
- Validate Outbox lease/retry behavior under concurrent workers.
- Add health checks and readiness/liveness endpoints.
- Review production configuration, secrets, logging, CORS, forwarded headers and rate-limit deployment behavior.
- Prepare deployment profiles, container build and release checklist.
- Actual Build/Run/test execution remains deferred until the user authorizes the final validation window.
