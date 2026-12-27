# ChowkBeram Common Architecture

## Goal

Provide small, independently consumable NuGet packages that standardize cross-cutting concerns for local goods and services discovery microservices without embedding domain behavior.

## Package boundaries

| Package | Responsibility | Allowed project dependencies |
| --- | --- | --- |
| Core | Result/error primitives, clock, common contracts | None |
| Web | ASP.NET Core response/problem details and registration | Core |
| Security | Authentication/authorization registration and safe current-user access | Core |
| Data | Npgsql registration for application-owned EF Core DbContext types | Core |
| Http | Resilient outbound HTTP abstractions and registration | Core |
| Caching | Cache contracts | Core |
| Messaging | Message contracts and publisher/consumer contracts | Core |
| Storage | Blob/object storage contracts | Core |
| Observability | OpenTelemetry registration and activity conventions | Core |
| Localization | Culture/request localization helpers | Core |
| Testing | Reserved for shared test helpers, excluded from packaging | Common packages (test-only) |

The sample service demonstrates composition, not a dependency of any common package.

## Runtime principles

- Twelve-Factor configuration is supplied through `IConfiguration` and environment variables.
- Dependency injection is the composition mechanism; registration methods are explicit and idempotence is not assumed.
- Async methods accept `CancellationToken` and avoid blocking calls.
- PostgreSQL is the production relational target; EF Core provider configuration is owned by the consuming service.
- OpenTelemetry exports are configured by the host and can be disabled in local development.
- ChowkBeram.Common.Security is an OAuth 2.0 resource-server library. An external OIDC provider owns identity, authentication flows, token issuance and signing keys. APIs validate signed JWT access tokens against discovered public keys. See [Security](SECURITY.md).
- A default Result<T> represents failure with the error code result.uninitialized. Successful results carry CommonError.None.
- Web accepts one X-Correlation-ID of 1 to 64 ASCII letters, digits, dots, underscores or hyphens. It replaces other values with a generated identifier. Problem Details includes correlationId and the distributed Activity traceId, falling back to the server request identifier when no Activity exists.
- Web event 1001 captures Method, StatusCode and ElapsedMs with CorrelationId and TraceId in scope. Use structured templates, stable event IDs and service.name. Observability enables trace and span tracking for logs. Observability__Otlp__Enabled enables export of logs, traces and metrics to a trusted collector. Observability__Otlp__Endpoint overrides the destination. Avoid credentials, query strings, personal claims and high-cardinality metric labels.

PageRequest uses one-based pages of 1 to 500 items and rejects offsets above Int32.MaxValue. PageResult represents a complete page from a consistent snapshot. Only page 1 is valid for an empty set, with zero total pages. TotalPages uses 64-bit integer arithmetic.

## Versioning and packaging

CI packs every packable src project at the shared version and verifies its manifest against central versions. An isolated consumer restores all publishable common packages from the local feed. Pull requests and main builds produce artifacts only. Publishing requires separate approval.

## Deliberate non-goals

No marketplace entities, pricing, catalog rules, provider workflows, custom crypto, custom retry engine, or fake completed infrastructure belongs in these packages.
