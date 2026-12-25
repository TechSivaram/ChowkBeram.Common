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

## Quality gates

Run from the repository root:

```powershell
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test --configuration Release --no-restore
```

Warnings are treated as errors in CI. New suppressions require a documented reason in the same change.

## Change discipline

1. Update `docs/IMPLEMENTATION-CHECKLIST.md` when a phase changes.
2. Add or update unit/integration tests with implementation changes.
3. Run build and tests after each phase.
4. Do not publish NuGet packages or push to a remote without explicit approval.
