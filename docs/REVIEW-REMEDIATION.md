# Review remediation

Reviewed commit: `059930c`  
Status: implementation in progress; no packages are published and no remote changes were pushed.

| Finding | Corrective action | Affected files | Test evidence | Status |
| --- | --- | --- | --- | --- |
| JWT authentication was not registered | Added native `JwtBearer` registration with issuer, audience, signing-key, lifetime and clock-skew validation; policy claims are configuration-driven. | `src/ChowkBeram.Common.Security/CurrentUser.cs`, `Directory.Packages.props`, sample `Program.cs` and settings | Security registration and token integration tests are planned in the test project; build verification is currently blocked by checkout `obj` ACLs. | Implemented; verification pending |
| Current user could be trusted without authentication | `ICurrentUser` derives identity only from the authenticated `HttpContext.User`; the sample pipeline calls authentication before authorization. | `src/ChowkBeram.Common.Security/CurrentUser.cs`, sample `Program.cs` | Pending host integration test. | Implemented; verification pending |
| Result/error invariants were weak | `CommonError` validates values; `Result<T>` has an explicit success bit and rejects `CommonError.None` for failures; pagination models enforce bounds. | `src/ChowkBeram.Common.Core/Primitives/*` | `CoreTests` covers default result, invalid failure, and pagination bounds. | Implemented |
| Problem Details, correlation and trace identifiers were missing | Added centralized Problem Details customization and correlation middleware; exception details remain excluded from production responses. | `src/ChowkBeram.Common.Web/WebServiceCollectionExtensions.cs` | Pending WebApplicationFactory integration test. | Implemented; verification pending |
| Health checks were missing | Added `AddHealthChecks` and mapped `/health` in the sample. | Web extension and sample `Program.cs` | Pending endpoint integration test. | Implemented; verification pending |
| PostgreSQL registration/testing was incomplete | Existing configurable Npgsql registration retained; a real PostgreSQL test requires Docker/Testcontainers, which is not available in this verification environment and is recorded as a blocker rather than a fake test. | `src/ChowkBeram.Common.Data/*`, `tests/*` | In-memory provider test currently passes only when build infrastructure is writable; PostgreSQL evidence is pending Docker. | Partially implemented; blocker |
| HTTP retries were unrestricted | Added `Microsoft.Extensions.Http.Resilience` standard handler and disabled retries for unsafe methods. | `src/ChowkBeram.Common.Http/*` | Registration test pending. | Implemented; verification pending |
| Observability was incomplete | OpenTelemetry ASP.NET Core, HTTP, runtime metrics and optional configuration-driven OTLP exporters are registered. | `src/ChowkBeram.Common.Observability/*` | Registration test pending. | Implemented; verification pending |
| CI did not audit/format/package artifacts | CI changes are staged in the workflow plan below; no package publishing is performed. | `.github/workflows/ci.yml` | CI must run on GitHub for hosted evidence. | Pending |
| Testing package was empty | Removed `UnitTest1.cs`; shared test utilities remain intentionally deferred until their API is justified. | `tests/.../UnitTest1.cs`, `src/ChowkBeram.Common.Testing` | Core tests now contain meaningful assertions. | Partially implemented |

## Verification blockers

- `dotnet restore` succeeds with NuGet auditing enabled after documenting the current upstream `Microsoft.Bcl.Cryptography` advisory suppression.
- Standard build/test commands are currently blocked by pre-existing `obj` files in the checkout being denied for writes by the environment identity. No generated artifacts were deleted.
- Docker/Testcontainers was not executed because no Testcontainers dependency was retained while its transitive `SSH.NET` advisories remain unresolved; this is an explicit security blocker, not a passing/skipped claim.
