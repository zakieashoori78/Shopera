# Shopera — Phase 6 Delivery Report: API Reliability & Cross-Cutting Concerns

## Baseline and execution policy

- Baseline: complete Phase 5 source archive, including .NET 10 and the transactional Outbox work.
- The project name in this phase and all project documentation is Shopera.
- No `dotnet restore`, `dotnet build`, application run, automated test, SQL execution, or database connection was performed, following the instruction to defer build/run/tests until all phases are complete.

## 1. Consistent API errors

- Expanded `ApiExceptionHandler` to map validation, domain, not-found, forbidden and concurrency failures to Problem Details.
- Added `traceId` and `correlationId` metadata.
- Kept internal exception details out of 500 responses.
- Added status-code pages so empty 4xx responses also have a consistent Problem Details body.
- Added an Application-layer `ConcurrencyException`; Infrastructure translates EF concurrency exceptions at the persistence boundary so API/Application do not depend on EF Core.

## 2. Central validation

- Added a global asynchronous FluentValidation MVC action filter.
- Registered it through DI and MVC filter services.
- Standardized model-binding errors as `ValidationProblemDetails`.
- Added validators for product update, product detail create/update and cart add/update.
- Tightened product, login and registration validation to align with persistence limits.

## 3. Correlation and observability

- Added `CorrelationIdMiddleware`.
- Validates incoming `X-Correlation-ID`, generates a safe value when missing/invalid, echoes it in the response, and adds it to the logging scope.
- Adds trace/correlation identifiers to error responses.
- Added structured request completion logging with method, path, status and elapsed time; request bodies and query strings are not logged.

## 4. Pagination

- Added generic `PagedResponse<T>`.
- Product list and search now use database-side pagination with stable ordering and a maximum page size of 100.
- Added total count and page metadata.
- Updated the Product repository port and Infrastructure implementation to count and fetch only the requested page.
- `ProductDetailService` retains its all-products repository operation; it was not broken by the new product paging port.

**API contract change:** `GET /api/product` and `GET /api/product/search` now return a paged object rather than a bare list/search-specific object. Clients must adapt to the new shape.

## 5. Authorization and resource ownership

- Product writes require the Admin role; catalog reads remain public.
- Product-detail writes require Admin; reads remain public.
- Cart endpoints require authentication and explicitly reject a missing NameIdentifier instead of passing null into Application.
- Checkout retains the User role requirement.
- Admin base controller now enforces Admin authorization.
- Login/register share a stable `api/auth` route and are explicitly anonymous.

## 6. Rate limiting

Added four endpoint policies (including product and product-detail admin writes):
- Authentication: 10/minute/IP.
- Catalog reads: 120/minute/IP.
- Checkout: 10/minute/user (IP fallback).
- Authenticated cart writes: 60/minute/user (IP fallback).

Rate-limit rejections return HTTP 429 Problem Details.

These are in-memory per-process limits. Distributed enforcement is required for globally consistent quotas across multiple API instances.

## 7. Transport and security hardening

- Restricted JWT accepted algorithm to HS256, required token expiration and reduced clock skew to 30 seconds.
- Added HSTS outside Development and retained HTTPS redirection.
- Added common security response headers.
- Added `Cache-Control: no-store` to authentication responses.
- Retained explicit-origin CORS validation and rejection of wildcard origins.

## 8. Source-level verification

Performed source-level checks for:
- XML and JSON syntax.
- Central package version management.
- .NET 10 target.
- API/Application/Infrastructure dependency boundaries.
- Changed Product repository/service/controller signatures.
- Validator discovery and filter registration.
- Rate-limit policy names versus endpoint attributes.
- Authorization attributes and route metadata.
- Correlation middleware and Problem Details wiring.
- C# delimiter balance.

These checks are not a substitute for compiler validation, integration tests, runtime security checks or API contract tests.

## 9. Deferred items

- No Build, Run or tests.
- No database operations or migration execution.
- No distributed rate-limit store.
- No forwarded-header trust configuration; this must be deployment-specific.
- No API versioning or compatibility adapter for the changed product list/search response shape.

## 10. Next phase

**Phase 7 — Automated Test Architecture & Quality Gates**
- Unit test strategy for Domain and Application.
- Infrastructure integration test strategy with isolated SQL Server/Testcontainers or an approved equivalent.
- API integration tests for auth, validation, authorization, pagination, rate limits and Problem Details.
- Architecture tests for Clean Architecture dependency rules.
- CI quality gates, analyzers and coverage policy.

The user's instruction to defer Build/Run/tests remains in force; Phase 7 will establish the test assets and quality gates without executing them unless the project plan is changed.
