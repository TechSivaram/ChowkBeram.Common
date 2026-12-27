# chowkberam-common

Reusable .NET 10 common libraries for ChowkBeram microservices.

The solution contains `ChowkBeram.Common.Core`, `Web`, `Security`, `Data`, `Http`, `Caching`, `Messaging`, `Storage`, `Observability`, `Localization`, and `Testing`. Boundaries are documented in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

ChowkBeram.Common.Security is an OAuth 2.0 resource-server library. An external OIDC identity provider issues access tokens. Read [Security and migration](docs/SECURITY.md) before configuring a service.

## Local verification

Use .NET SDK 10.0.405, Python 3.10+ and a test PostgreSQL database. Set ConnectionStrings__TestPostgres through an environment or secret provider. The integration test uses a transaction and a temporary table. A missing connection fails the full suite. CI supplies PostgreSQL 18. Use a new results directory for each coverage run.

```powershell
dotnet restore --locked-mode -warnaserror
dotnet tool restore
dotnet build --configuration Release --no-restore
dotnet format --verify-no-changes --no-restore
dotnet package list --vulnerable --include-transitive --no-restore
$results = "artifacts/results-$([guid]::NewGuid())"
dotnet test -c Release --no-build --no-restore --collect:"XPlat Code Coverage;Format=cobertura,opencover" --logger trx --results-directory $results
python eng/test_coverage.py
python eng/coverage.py $results
python eng/packages.py
```

The coverage gate requires 85% lines and 70% branches across instrumented assemblies. The package check restores into an empty cache and requires NuGet.org access. To run only the tests independent of PostgreSQL, use `dotnet test -c Release --filter "Database!=Postgres"`.

The repository tracks per-project packages.lock.json files. For an intentional dependency update, run `dotnet restore --force-evaluate`, review the lock-file changes and rerun locked restore. These locks reproduce the repository build. Consuming applications resolve their own dependency graphs.

TRX can duplicate coverage attachments. The gate counts identical copies once and uses the pinned ReportGenerator tool for distinct reports. Keep OpenCover alongside Cobertura so the merger can distinguish individual branch paths. Distinct summary-only reports cannot be safely merged.

## Consume packages

The proposed prerelease is `0.1.0-preview.2`. Use the local feed under `artifacts/packages` after verification. The empty Testing project stays in the solution and is excluded from packaging.

For a .NET 10 ASP.NET Core project without central package management, add these references inside the project element. With central package management, move the versions into Directory.Packages.props.

```xml
<ItemGroup>
  <PackageReference Include="ChowkBeram.Common.Web" Version="0.1.0-preview.2" />
  <PackageReference Include="ChowkBeram.Common.Security" Version="0.1.0-preview.2" />
  <PackageReference Include="ChowkBeram.Common.Observability" Version="0.1.0-preview.2" />
</ItemGroup>
```

```csharp
using ChowkBeram.Common.Observability;
using ChowkBeram.Common.Security;
using ChowkBeram.Common.Web;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddChowkBeramWeb();
builder.Services.AddChowkBeramSecurity(builder.Configuration);
builder.Services.AddChowkBeramObservability("catalog-service", builder.Configuration);

var app = builder.Build();
app.UseChowkBeramWeb();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapGet("/private", () => "Authenticated").RequireAuthorization();
app.Run();
```

Set `Security__Jwt__Authority` and `Security__Jwt__Audience` to the exact HTTPS issuer and API audience before starting the service.

The sample service uses a singleton `InMemoryListingRepository` that returns two fixed listings. It has no persistent store and requires no database connection. Health checks allow anonymous access. Reading listings requires the `listings.read` scope. PostgreSQL is exercised separately by the Data integration test.

See [docs/IMPLEMENTATION-CHECKLIST.md](docs/IMPLEMENTATION-CHECKLIST.md) for unfinished provider-specific work.

### Restore from GitHub Packages in another private repository

After publication, open each required package's **Package settings → Manage Actions access**. Add the consuming repository with **Read** access, including for transitive packages such as Core. Keep package visibility private. The consuming workflow uses its own repository token.

Merge the following sources and mapping into the consuming repository's `NuGet.Config`. Preserve any other required private sources and mappings. The specific prefix routes ChowkBeram packages to GitHub Packages while public dependencies resolve from NuGet.org.

```xml
<configuration>
  <packageSources>
    <clear />
    <add key="ChowkBeram" value="https://nuget.pkg.github.com/TechSivaram/index.json" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="ChowkBeram"><package pattern="ChowkBeram.Common.*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
```

For a consumer with committed NuGet lock files, add the following job under `jobs`. When adding or updating references, regenerate and review the consuming repository's lock files before running locked CI.

```yaml
build:
  runs-on: ubuntu-24.04
  permissions:
    contents: read
    packages: read
  steps:
    - uses: actions/checkout@v7.0.1
    - uses: actions/setup-dotnet@v6.1.0
      with:
        dotnet-version: '10.0.x'
    - run: dotnet restore --locked-mode
      env:
        NuGetPackageSourceCredentials_ChowkBeram: Username=${{ github.actor }};Password=${{ secrets.GITHUB_TOKEN }}
    - run: dotnet build -c Release --no-restore
```

For local development, use a GitHub personal access token (classic) with `read:packages` and an account with package read access. Supply `NuGetPackageSourceCredentials_ChowkBeram` through a secret manager in the format `Username=YOUR_LOGIN;Password=YOUR_TOKEN`. Match the source name's capitalization on Linux. Keep credentials out of source control. See [GitHub's NuGet registry guide](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry).

## Licensing

TechSivaram's ChowkBeram Common Module is proprietary. Review [LICENSE.txt](LICENSE.txt) for the proposed terms governing authorized use and private distribution. Each of the ten packages includes this file at its root. Third-party components retain their own licenses. When distributing an application, review its resolved dependencies and include all required license texts, notices, attributions and source offers.

## Private releases

Owner review of the exact license text and release approval are pending. Configure required reviewers on the `nuget-release` GitHub environment. After both approvals, manually dispatch **Publish verified private NuGet packages** against `v0.1.0-preview.2` and select the approval checkbox. Creating a tag alone never publishes.

CI verifies the NuSpec license metadata and compares each packaged license byte for byte with the repository copy. The publish workflow checks the verified artifacts against the tagged source before uploading. Only the publish job gets `packages: write` through the built-in `GITHUB_TOKEN`. No custom feed secrets are needed.
