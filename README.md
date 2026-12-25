# chowkberam-common

Reusable .NET 10 common libraries for ChowkBeram microservices.

The solution contains `ChowkBeram.Common.Core`, `Web`, `Security`, `Data`, `Http`, `Caching`, `Messaging`, `Storage`, `Observability`, `Localization`, and `Testing`. Boundaries are documented in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Local verification

```powershell
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test --configuration Release --no-restore
dotnet pack src/ChowkBeram.Common.Core/ChowkBeram.Common.Core.csproj --configuration Release --no-build
```

## Consume packages

Configure the private NuGet feed in the consuming service's `NuGet.Config` and authenticate using the feed provider. Never commit credentials.

```xml
<PackageReference Include="ChowkBeram.Common.Core" Version="1.0.0" />
<PackageReference Include="ChowkBeram.Common.Web" Version="1.0.0" />
<PackageReference Include="ChowkBeram.Common.Data" Version="1.0.0" />
```

```csharp
builder.Services.AddChowkBeramWeb();
builder.Services.AddChowkBeramSecurity();
builder.Services.AddChowkBeramPostgres<MyDbContext>(builder.Configuration);
builder.Services.AddChowkBeramObservability("catalog-service");
```

Set `ConnectionStrings__DefaultConnection` and exporter settings through environment variables or the host's secret/configuration provider. The sample service demonstrates API, application, and data-access composition.

See [docs/IMPLEMENTATION-CHECKLIST.md](docs/IMPLEMENTATION-CHECKLIST.md) for unfinished provider-specific work.
