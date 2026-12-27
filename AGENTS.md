# ChowkBeram Common Engineering Guide

## Scope

This repository contains reusable, production-oriented .NET 10 libraries for ChowkBeram services. Libraries must remain platform-focused and must not contain ChowkBeram marketplace business rules.

## Architecture rules

- `ChowkBeram.Common.Core` is the lowest-level package and has no project dependencies.
- `Web`, `Security`, `Data`, and `Observability` may depend on `Core` only (plus external packages).
- `Http`, `Caching`, `Messaging`, `Storage`, and `Localization` may depend on `Core`; they must not depend on application or sample-service code.
- `Testing` may reference all common packages to provide test fixtures, but production packages must never reference it.
- Dependencies flow inward toward stable abstractions. No circular references, service locators, ambient mutable state, or hidden I/O.
- Public APIs use nullable reference types, XML documentation where useful, cancellation tokens for async I/O, and `ValueTask` only when it provides a measurable benefit.
- Configuration comes from environment/configuration providers; credentials and connection strings are never committed.

## Identity and logging

ChowkBeram.Common.Security is an OAuth 2.0 resource-server library. Identity provider responsibilities stay with an external OIDC provider. Keep token issuance, private signing material, passwords and refresh flows outside production code. Only test fixtures may mint disposable tokens. Use the issuer and subject together, declare policies explicitly and opt public routes into anonymous access.

Never log credentials, bearer tokens, request bodies or personal claims. Use structured templates and trace-aware scopes. See docs/SECURITY.md.

## Quality gates

Use the SDK pinned in global.json. Supply ConnectionStrings__TestPostgres for a disposable PostgreSQL database and run from the repository root. Use a fresh results directory per run.

```powershell
dotnet restore --locked-mode -warnaserror
dotnet tool restore
dotnet build --configuration Release --no-restore
$results = "artifacts/results-$([guid]::NewGuid())"
dotnet test --configuration Release --no-restore --collect:"XPlat Code Coverage;Format=cobertura,opencover" --logger trx --results-directory $results
dotnet format --verify-no-changes --no-restore
dotnet package list --vulnerable --include-transitive --no-restore
python eng/test_coverage.py
python eng/coverage.py $results
python eng/packages.py
```

Warnings are treated as errors in CI. New suppressions require a documented reason in the same change.

## Change discipline

1. Update `docs/IMPLEMENTATION-CHECKLIST.md` when a phase changes.
2. Add or update unit/integration tests with implementation changes.
3. Run build and tests after each phase.
4. Do not publish NuGet packages or push to a remote without explicit approval.
