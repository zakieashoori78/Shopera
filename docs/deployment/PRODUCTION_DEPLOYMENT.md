# Shopera Production Deployment & Integration Readiness — Phase 8

## 1. Deployment architecture

The deployment assets provide:
- Multi-stage .NET 10 API container.
- SQL Server 2022 container with persistent named storage.
- Private Docker network between API and database.
- API published only on host loopback by default, for a local reverse proxy.
- Required environment-supplied secrets; no production credentials are committed.
- Non-root API container, read-only root filesystem, dropped Linux capabilities and `no-new-privileges`.
- Liveness and database readiness endpoints.
- A CI workflow that builds the container image without publishing it.

TLS termination is expected at a trusted reverse proxy/load balancer. Do not expose the container's HTTP port directly to the public internet.

## 2. Required configuration

Copy `.env.example` into a deployment secret store or a protected environment file. Never commit the real file.

Required values:
- `SQL_SA_PASSWORD`: strong SQL Server SA password meeting SQL Server complexity requirements. Avoid semicolons because this example interpolates the value into a connection string.
- `JWT_ISSUER`: exact issuer used when signing tokens.
- `JWT_AUDIENCE`: exact audience expected by API clients.
- `JWT_KEY`: cryptographically random key with at least 32 UTF-8 bytes. Prefer 64 or more random bytes.
- `CORS_ALLOWED_ORIGIN`: exact HTTPS frontend origin; no wildcard.
- `ALLOWED_HOSTS`: explicit API host names, semicolon-separated if multiple.
- `REVERSE_PROXY_IP`: actual source IP of the trusted reverse proxy as observed by the API container. Do not copy the example placeholder without checking the Docker/network topology.

Additional Outbox options can be tuned through environment variables. Their values are validated at application startup.

Use a secret manager in production (Docker secrets, Kubernetes Secrets backed by a cloud secret store, or the platform's equivalent). Environment files are suitable only when protected by the host's permissions and deployment process.

## 3. Database migration procedure

**Do not start the API before the schema migration has been applied.** The API's infrastructure initializer seeds Identity roles and therefore expects the database schema to exist.

Recommended single-run deployment sequence:

1. Build the API image.
2. Start only SQL Server and wait for its health check.
3. Apply EF Core migrations once from a controlled deployment runner.
4. Start or roll out API instances.
5. Verify `/health/live` and `/health/ready`.

PowerShell example (run from repository root on a deployment runner with the .NET 10 SDK and EF tooling installed):

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=YOUR_SQL_HOST;Database=Shopera;User Id=sa;Password=YOUR_SECRET;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
$env:Jwt__Issuer = "https://api.example.com"
$env:Jwt__Audience = "https://shopera.example.com"
$env:Jwt__Key = "LOAD_FROM_SECRET_STORE_WITH_AT_LEAST_32_UTF8_BYTES"
$env:Cors__AllowedOrigins__0 = "https://shopera.example.com"
$env:AllowedHosts = "api.example.com"

dotnet ef database update `
  --project .\Shopera.Infrastructure\Shopera.Infrastructure.csproj `
  --startup-project .\Shopera.Api\Shopera.Api.csproj `
  --configuration Release
```

Supply the real values securely; do not paste them into shell history or CI logs. Run migrations as a one-off deployment job with a single owner. Do not have every API replica apply migrations during startup.

The Phase 8 migration adds `Orders.CheckoutRequestKey` and a filtered unique index on `(UserId, CheckoutRequestKey)`. Existing orders remain valid because the new column is nullable.

## 4. Docker Compose sequence

```powershell
docker compose up -d sqlserver
docker compose ps
```

After SQL Server reports healthy, apply migrations using the controlled deployment runner described above. Then:

```powershell
docker compose up -d --build api
docker compose ps
```

The API is bound to `127.0.0.1` on the host by default. Configure the reverse proxy to forward traffic to that local port and send:
- `X-Forwarded-For`
- `X-Forwarded-Proto`

The proxy source IP must be configured in `ForwardedHeaders:KnownProxies`. The application does not trust arbitrary forwarded headers.

## 5. Health endpoints

| Endpoint | Purpose | Dependency |
|---|---|---|
| `GET /health/live` | Process is running and can accept traffic | No database check |
| `GET /health/ready` | Instance is ready to serve database-backed requests | SQL Server connectivity |

The readiness response does not include exception details or connection strings. A failed readiness probe should remove the instance from traffic; it should not automatically restart the database.

## 6. Checkout idempotency

The checkout endpoint now requires an `Idempotency-Key` request header.

Example:

```http
POST /api/buy/checkout
Authorization: Bearer <access-token>
Idempotency-Key: checkout-2026-11-04-9f8e7d6c
```

Contract:
- Key length: 1–128 printable characters.
- Key scope: authenticated user.
- Repeating a successful checkout with the same key returns the original order, invoice and total; it does not consume the cart or inventory again.
- Reusing the same key for another user's checkout is independent because keys are scoped to `UserId`.
- A new checkout attempt must use a new key.
- Checkout uses a SQL Server `SERIALIZABLE` transaction, an `UPDLOCK, HOLDLOCK` key lookup and a filtered unique index to coordinate concurrent requests across API replicas.
- Product stock is already configured as a concurrency token; a conflicting stock update fails rather than silently overwriting a concurrent update.

Clients should generate a cryptographically random key once per checkout attempt and reuse that same key for network retries. They must not generate a new key for each retry.

## 7. Outbox delivery semantics

The Outbox worker uses database leases and conditional claims so concurrent workers do not intentionally dispatch the same unexpired claim.

Delivery is **at least once**, not exactly once: a process can dispatch a handler successfully and crash before marking the message processed. Therefore every external side-effect handler must be idempotent (for example, use the Outbox message ID as a downstream idempotency key).

Operational recommendations:
- Monitor pending, retrying and dead-lettered Outbox message counts.
- Alert on messages older than the expected processing SLO.
- Provide a reviewed dead-letter replay procedure.
- Keep handlers bounded and cancellation-aware.
- Do not perform long external network calls while holding a database transaction.
- The current sample handlers are logging handlers; production business integrations need explicit idempotency and observability.

## 8. Rate limiting and multi-replica deployments

The current ASP.NET Core rate limiter is process-local. With multiple API replicas, each replica has its own counters. Put a distributed rate limiter at the API gateway/WAF or replace the in-process limiter with a shared implementation before relying on a global quota.

Rate limiting by remote IP also depends on correctly configured forwarded headers and trusted proxy addresses.

## 9. TLS, proxy and host security

- Terminate TLS at a trusted reverse proxy or load balancer.
- Redirect HTTP to HTTPS at the edge.
- Forward the original scheme and client IP.
- Configure only actual proxy IPs under `ForwardedHeaders:KnownProxies`.
- Set exact HTTPS CORS origins.
- Set exact `AllowedHosts`.
- Keep Swagger disabled in Production.
- Do not expose SQL Server's port publicly.
- Restrict the API host port to loopback or a private network.
- Rotate JWT and database credentials through a controlled secret rotation process.

## 10. Backup, restore and operations

Before production launch:
- Configure scheduled SQL Server full backups and appropriate differential/log backup strategy.
- Encrypt backups at rest and in transit.
- Store backups outside the database host.
- Test restore into a separate environment and record recovery time.
- Define RPO/RTO and retention.
- Monitor CPU, memory, disk, database connections, HTTP 5xx/429, latency and Outbox backlog.
- Centralize structured logs and correlate by `X-Correlation-ID`/trace ID.
- Define a rollback plan for application images and forward-only database migrations.
- Test the deployment with production-like data volume and concurrency.

The `.env.example` uses SQL Server Developer edition for local/non-production evaluation only. Set `MSSQL_PID` to a properly licensed edition for production. The Compose sample uses the SQL Server `sa` account for a compact single-host bootstrap example. Before production approval, provision a dedicated least-privilege SQL login for Shopera and replace the API connection string credentials; never run the application with the `sa` account. The Compose sample's `TrustServerCertificate=True` is suitable only for a private single-host container network with a self-signed SQL Server certificate. For production, install a certificate trusted by the API container and set `TrustServerCertificate=False`.

The named Docker volume in the Compose file is persistent storage, not a backup.

## 11. Release gates

A release candidate is not production-approved until the following are completed in a controlled environment:

- `dotnet restore` and Release build.
- All unit, integration and architecture tests.
- Testcontainers SQL Server tests, including simultaneous Outbox workers.
- API tests for idempotent checkout, user ownership, role access and error contracts.
- Migration upgrade and rollback/recovery rehearsal on a disposable database copy.
- Container image vulnerability scan and SBOM generation.
- Reverse-proxy/TLS/forwarded-header validation.
- Backup restore rehearsal.
- Load and concurrency tests, especially checkout stock contention.
- Secret scan and production configuration review.

**Execution status for this delivery:** none of the commands above were run. No container was built or started, no database was connected, and no migration or test was executed.


## 12. Observability, metrics and tracing (Phase 9)

### Structured logs
The API emits JSON console logs with UTC timestamps. Request logs avoid query strings and request/response bodies. Correlation scopes include `CorrelationId` and `TraceId`; clients can supply a safe `X-Correlation-ID` (1–64 letters, digits, `.`, `_` or `-`) and receive the normalized value in the response header.

Do not add authorization headers, access tokens, passwords, payment data, full request bodies, or personal customer data to logs. Centralize container stdout/stderr in the hosting platform's log collector and define retention/access controls.

### Metrics instruments
The API defines the following `System.Diagnostics.Metrics` instruments under meter `Shopera.Api` (version `1.0.0`):

| Instrument | Type | Meaning |
|---|---|---|
| `shopera.http.server.requests` | Counter | Completed non-health HTTP requests |
| `shopera.http.server.request.duration` | Histogram (ms) | Request latency |
| `shopera.http.server.request.failures` | Counter | Unhandled exceptions and 5xx responses |
| `shopera.http.server.rate_limit.rejections` | Counter | Rate-limit rejections |

Health endpoints are intentionally excluded from request-volume and latency metrics. Metric dimensions are limited to HTTP method and status code; URL, query string, user ID and correlation ID are not metric labels, preventing high-cardinality and sensitive dimensions.

These instruments are compatible with .NET `Meter` listeners and OpenTelemetry SDK/exporters. **An exporter/collector is not bundled or enabled by this source change.** Before relying on dashboards or alerts, install and configure an approved OpenTelemetry SDK/auto-instrumentation agent and OTLP collector for the target platform. Set service identity consistently (for example, `service.name=shopera-api`) and verify that telemetry reaches the backend.

### Distributed tracing
`Shopera.Api` exposes an `ActivitySource` named `Shopera.Api`. Standard ASP.NET Core and EF Core instrumentation should be enabled through the selected OpenTelemetry distribution. Propagate W3C trace context through the reverse proxy. Correlation IDs are for log correlation; use trace/span IDs for distributed trace causality.

### Starter SLOs (confirm against real traffic)
- Availability: at least 99.9% successful non-health requests over a rolling 30-day window, excluding agreed maintenance.
- Latency: p95 under 500 ms for catalog reads and under 1.5 s for checkout API processing, excluding downstream payment-provider time until that integration exists.
- Errors: 5xx rate under 0.5% over a rolling 15-minute window.
- Saturation: alert before sustained CPU > 80%, memory > 80%, or SQL connection pool exhaustion.
- Outbox: alert on oldest unprocessed message age and dead-letter growth; choose thresholds from business delivery objectives.

These are proposed starting objectives, not measured service performance. Establish baselines with representative load tests before adopting them as contractual SLOs.

### Dashboards and alerts
Create dashboards for request rate, p50/p95/p99 latency, 4xx/5xx rates, 429 rejections, SQL connectivity/latency, CPU/memory, container restarts and Outbox backlog/oldest age. Alert on sustained 5xx spikes, readiness failures, exhausted storage, Outbox dead-letter growth and certificate expiry. Route alerts to an owned on-call destination and test the notification path.
