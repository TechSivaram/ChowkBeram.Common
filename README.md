# chowkberam-common

Reusable .NET 10 common libraries for ChowkBeram microservices.

The solution contains `ChowkBeram.Common.Core`, `Web`, `Security`, `Data`, `Http`, `Caching`, `Messaging`, `Storage`, `Observability`, `Localization`, and `Testing`. Boundaries are documented in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

ChowkBeram.Common.Security is an OAuth 2.0 resource-server library. An external OIDC identity provider issues access tokens. Read [Security and migration](docs/SECURITY.md) before configuring a service.

## Local verification

Use .NET SDK 10.0.405, Python 3.10+ and a test PostgreSQL database. Set ConnectionStrings__TestPostgres through an environment or secret provider. The integration test uses a transaction and a temporary table. A missing connection fails the full suite. CI supplies PostgreSQL 18. Use a new results directory for each coverage run.

```powershell
dotnet restore -warnaserror
dotnet build --configuration Release --no-restore
dotnet format --verify-no-changes --no-restore
dotnet package list --vulnerable --include-transitive --no-restore
dotnet test -c Release --no-build --collect:"XPlat Code Coverage" --results-directory artifacts/results
python eng/coverage.py artifacts/results
python eng/packages.py
```

The coverage gate requires 85% lines and 70% branches across instrumented assemblies. The package check restores into an empty cache and requires NuGet.org access. To run only the tests independent of PostgreSQL, use `dotnet test -c Release --filter "Database!=Postgres"`.

## Consume packages

Configure the private NuGet feed in the consuming service's `NuGet.Config` and authenticate using the feed provider. Never commit credentials.

```xml
<PackageReference Include="ChowkBeram.Common.Core" Version="1.0.0" />
<PackageReference Include="ChowkBeram.Common.Web" Version="1.0.0" />
<PackageReference Include="ChowkBeram.Common.Data" Version="1.0.0" />
```

```csharp
builder.Services.AddChowkBeramWeb();
builder.Services.AddChowkBeramSecurity(builder.Configuration);
builder.Services.AddChowkBeramPostgres<MyDbContext>(builder.Configuration);
builder.Services.AddChowkBeramObservability("catalog-service");
```

Replace the sample authority placeholder and audience with the exact provider issuer and API audience. The sample exposes anonymous health checks and requires the listings.read scope on listings. Set `ConnectionStrings__DefaultConnection` and exporter settings through environment variables or the host's secret/configuration provider. The sample service demonstrates API, application, and data-access composition.

See [docs/IMPLEMENTATION-CHECKLIST.md](docs/IMPLEMENTATION-CHECKLIST.md) for unfinished provider-specific work.

## Private releases

After explicit approval, dispatch the publish workflow against a tag matching the central version (for example v1.0.0) and select the approval input. Configure reviewers on the nuget-release environment and supply PRIVATE_NUGET_SOURCE and PRIVATE_NUGET_API_KEY there. The workflow pushes the packages produced by the same verification run. Tag creation alone never publishes.
