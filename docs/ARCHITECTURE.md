# ChowkBeram Common Architecture

## Goal

Provide small, independently consumable NuGet packages that standardize cross-cutting concerns for local goods and services discovery microservices without embedding domain behavior.

## Package boundaries

| Package | Responsibility | Allowed project dependencies |
| --- | --- | --- |
| Core | Result/error primitives, clock, common contracts | None |
| Web | ASP.NET Core response/problem details and registration | Core |
| Security | Authentication/authorization registration and safe current-user access | Core |
| Data | EF Core conventions, DbContext base, transaction helpers | Core |
| Http | Resilient outbound HTTP abstractions and registration | Core |
| Caching | Cache contracts and decorators | Core |
| Messaging | Message contracts and publisher/consumer contracts | Core |
| Storage | Blob/object storage contracts | Core |
| Observability | OpenTelemetry registration and activity conventions | Core |
| Localization | Culture/request localization helpers | Core |
| Testing | Test clocks, builders, integration helpers | Common packages (test-only) |

The sample service demonstrates composition, not a dependency of any common package.

## Runtime principles

- Twelve-Factor configuration is supplied through `IConfiguration` and environment variables.
- Dependency injection is the composition mechanism; registration methods are explicit and idempotence is not assumed.
- Async methods accept `CancellationToken` and avoid blocking calls.
- PostgreSQL is the production relational target; EF Core provider configuration is owned by the consuming service.
- OpenTelemetry exports are configured by the host and can be disabled in local development.
- Security uses framework-provided authentication/authorization and platform cryptography only.

## Versioning and packaging

Packages share a centrally managed version and are packed by GitHub Actions on version tags. Publishing targets a private NuGet feed through a repository secret; the workflow never contains credentials.

## Deliberate non-goals

No marketplace entities, pricing, catalog rules, provider workflows, custom crypto, custom retry engine, or fake completed infrastructure belongs in these packages.
