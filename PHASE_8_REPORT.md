# Shopera — Phase 8 Delivery Report

## Scope
Final Integration Readiness & Deployment Hardening. The complete Phase 7 project tree was used as the baseline.

## Implemented

### Checkout idempotency
- Added nullable `Order.CheckoutRequestKey`, validated to 1–128 printable characters.
- Added a filtered unique SQL Server index on `(UserId, CheckoutRequestKey)`.
- Added EF Core migration `20261104150000_AddCheckoutIdempotencyKey`, its target-model designer, and updated the model snapshot.
- Added repository lookups for order-by-user/key and invoice-by-order.
- Changed checkout contract to require the `Idempotency-Key` header.
- Checkout now runs a `SERIALIZABLE` transaction, uses an `UPDLOCK, HOLDLOCK` key-range lookup, checks for an existing completed checkout first and returns the original order/invoice/total for a retry.
- Extended `IUnitOfWork.BeginTransactionAsync` with an isolation-level parameter (default remains ReadCommitted).
- Added domain tests for checkout key validation and an architecture metadata test for the unique filtered index.

### Outbox concurrency and options
- Added a SQL Server integration test that runs two Outbox processors concurrently against the same message and asserts one dispatch.
- Added fail-fast startup validation for Outbox batch size, polling interval, retry count, lease duration and retry delays.

### Health and readiness
- Added SQL Server readiness health check.
- Added `/health/live` (no external dependency) and `/health/ready` (database connectivity) endpoints.
- Health responses do not expose connection strings or exception details.

### Production and proxy hardening
- Production requires explicit `AllowedHosts`.
- Production CORS origins must be explicit HTTPS origins.
- Added configurable trusted `ForwardedHeaders:KnownProxies` and enabled forwarded headers before HTTPS redirection.
- Existing HTTPS redirection, HSTS, security headers, JWT validation and auth rate limits remain in place.

### Container and deployment
- Added multi-stage .NET 10 Dockerfile.
- Added `.dockerignore`.
- Added Docker Compose topology with SQL Server 2022, configurable licensed edition (Developer marked non-production only), persistent database volume, private network, SQL health gate, API loopback-only binding, non-root runtime, read-only root filesystem, dropped capabilities and no-new-privileges.
- Added `.env.example` with placeholders only.
- Added GitHub Actions container build workflow (builds but does not publish).
- Added detailed production deployment, migration, proxy, health, idempotency, Outbox, backup and release-gate documentation.

## Files added/updated
- `Dockerfile`
- `.dockerignore`
- `docker-compose.yml`
- `.env.example`
- `.github/workflows/container-build.yml`
- `docs/deployment/PRODUCTION_DEPLOYMENT.md`
- `Shopera.Infrastructure/Health/SqlServerReadinessHealthCheck.cs`
- `Shopera.Infrastructure/Migrations/20261104150000_AddCheckoutIdempotencyKey.cs`
- Updated Domain Order, checkout API/application contracts, repositories, UnitOfWork, order configuration, model snapshot, Infrastructure DI and API Program.
- Updated tests and central package management. The test suite now contains 37 test methods in the source tree (not executed).

## Important behavior changes
- Checkout now requires `Idempotency-Key`; clients must reuse the same key for retries of the same attempt.
- Production deployment must provide explicit HTTPS CORS origins and non-wildcard AllowedHosts.
- API must not be started before the database migration has been applied.
- Reverse proxy IPs must be explicitly trusted.

## Execution policy
No `dotnet restore`, `dotnet build`, `dotnet test`, API run, Docker build, Docker Compose startup, SQL connection, database migration, vulnerability scan or deployment was executed. Source and configuration checks only.

## Remaining release prerequisites
- Run migration and all test suites in a disposable integration environment.
- Validate reverse proxy IP and TLS termination on the actual hosting network.
- Add shared/distributed rate limiting before scaling API replicas.
- Ensure all real external Outbox handlers are idempotent.
- Complete backup/restore, vulnerability scan, SBOM, load test and operational alerting before production approval.

## Next recommended stage
Phase 9 — Release Validation & Observability: execute the authorized validation matrix, close compiler/test findings, add metrics/tracing and production dashboards, and complete release candidate sign-off.
