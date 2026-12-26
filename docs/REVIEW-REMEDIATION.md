# Second remediation

## Changes for consumers

- ChowkBeram.Common.Security is an OAuth 2.0 resource-server library. Configure a trusted external issuer and API audience. Migrate old scope policies to Scopes and mark public routes explicitly. See [Security](SECURITY.md).
- Replace inheritance from ChowkBeramDbContext with DbContext. The removed class only forwarded SaveChangesAsync. AddChowkBeramPostgres accepts ordinary EF Core contexts.
- Handle result.uninitialized when reading a default Result<T>. Treat correlation IDs as untrusted identifiers. Web bounds and normalizes them before error handling and structured logging.
- Upgrade deployed runtimes to at least 10.0.16 on .NET 10. The earlier Security graph resolved Microsoft.Bcl.Cryptography 10.0.2 through IdentityModel. Central pinning now includes 10.0.16 in the packed manifest. The [advisory](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) is no longer suppressed.

## Local evidence

On 2026-12-27 a clean checkout with SDK 10.0.405 and runtime 10.0.16 passed restore, Release compilation with warnings as errors, and formatting verification. All 42 tests passed without skips. Cobertura reported 223/234 lines and 174/224 branches across the six instrumented libraries. The audit covered 13 projects and 82 distinct resolved package/version pairs with no reported vulnerabilities.

ASP.NET Core TestServer exercised the actual bearer handler with a disposable RSA issuer, simulated HTTPS discovery and JWKS responses. PostgreSQL 18 ran on loopback in a disposable cluster. The integration test performed a transactional write and read. HTTP tested retry behavior for GET and POST. Telemetry tests captured a metric and correlated structured log in memory.

The package check inspects each library manifest and runs a consumer using local packages and a fresh dependency cache. GitHub-hosted execution, external provider interoperability and deployment to production remain outside local verification. No packages were published.
