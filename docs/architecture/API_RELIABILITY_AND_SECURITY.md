# API Reliability, Consistency and Security — Phase 6

## Error contract

- Unhandled and known application exceptions are translated by `ApiExceptionHandler` into RFC 9457-style `ProblemDetails`.
- Validation errors use `ValidationProblemDetails` with a stable `errors` dictionary.
- Empty 4xx responses are populated through ASP.NET Core status-code pages.
- Responses include `traceId`; correlation-aware errors also include `correlationId`.
- Expected mappings:
  - FluentValidation / model binding: 400
  - Domain rule violation: 422
  - Missing resource (`KeyNotFoundException`): 404
  - Authenticated but forbidden operation: 403
  - Optimistic concurrency conflict: 409
  - Unhandled exception: 500 with no internal exception detail returned to the client
- Client-aborted requests are not converted into 500 responses.

## Validation

A global MVC action filter resolves registered `IValidator<T>` validators for action-bound request DTOs. Validation is asynchronous and respects request cancellation. ASP.NET Core model-binding errors use the same `ValidationProblemDetails` response shape.

Validators are registered in the Application assembly. Request DTO validation does not replace Domain invariants; domain methods and database constraints remain authoritative.

## Correlation and observability

- `X-Correlation-ID` is accepted only when it matches `[A-Za-z0-9._-]{1,64}`.
- Invalid/missing values are replaced with the current Activity trace ID or a generated identifier.
- The response echoes `X-Correlation-ID`.
- The correlation ID and trace ID are added to a logging scope.
- Internal exception details are logged server-side and are not returned to clients.

When running behind a reverse proxy, configure ASP.NET Core Forwarded Headers with explicit trusted proxies/networks before relying on client IP based throttling. Do not blindly trust arbitrary `X-Forwarded-For` values.

## Pagination contract

Product collection endpoints now return `PagedResponse<T>`:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalCount": 0,
  "totalPages": 0,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

- Default page: 1
- Default page size: 20
- Maximum page size: 100
- Invalid page/pageSize values return 400 validation details at the API boundary.
- Application services independently validate paging inputs for non-HTTP callers.
- Ordering is stable by product ID.

This changes the response shape of `GET /api/product` and `GET /api/product/search`; API clients must be updated.

## Authorization review

- Product reads are anonymous.
- Product create/update/delete require the `Admin` role.
- Product-detail reads are anonymous.
- Product-detail create/update/delete require the `Admin` role.
- Cart endpoints require authentication and derive the owner ID exclusively from the validated JWT NameIdentifier claim.
- Checkout requires the `User` role.
- Login and registration are anonymous and have dedicated throttling.
- Admin base controllers require the `Admin` role by default.

No client-supplied user ID is trusted for cart ownership.

## Rate limiting

| Policy | Partition | Limit |
|---|---|---:|
| `Authentication` | Client IP | 10 requests/minute |
| `CatalogRead` | Client IP | 120 requests/minute |
| `Checkout` | Authenticated user ID (fallback IP) | 10 requests/minute |
| `AuthenticatedWrite` | Authenticated user ID (fallback IP) | 60 requests/minute |

Rejected requests return HTTP 429 with `application/problem+json`. These are in-memory per-process limits; a multi-instance deployment needs a distributed rate-limit store or gateway-level enforcement for globally consistent quotas.

## Security headers and transport

- HSTS is enabled outside Development.
- HTTPS redirection remains enabled.
- `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, and a restrictive `Permissions-Policy` are added.
- Authentication responses use `Cache-Control: no-store`.
- JWT validation is restricted to HMAC-SHA256, requires expiration, validates issuer/audience/signature/lifetime and uses a 30-second clock skew.
- CORS requires explicit HTTP/HTTPS origins; wildcard origins are rejected at startup.

## Operational limitations

- In-memory rate limiting is per application process, not distributed.
- The API still requires production secrets and allowed origins through a secure configuration provider.
- Trusted proxy configuration is deployment-specific and must be configured before enabling forwarded headers.
- Build, runtime, integration and security tests remain deferred until all planned phases are complete.
