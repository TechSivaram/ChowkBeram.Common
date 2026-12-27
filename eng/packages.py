"""Pack libraries, check declared dependency versions, run an isolated consumer."""
import json
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path
from xml.sax.saxutils import quoteattr

root = Path(__file__).resolve().parents[1]
feed = root / "artifacts/packages"
feed.mkdir(parents=True, exist_ok=True)
projects = sorted(p for p in root.glob("src/*/*.csproj")
                  if ET.parse(p).findtext(".//IsPackable", "true").lower() != "false")
versions = {x.get("Include"): x.get("Version")
            for x in ET.parse(root / "Directory.Packages.props").iter("PackageVersion")}
version = ET.parse(root / "Directory.Build.props").findtext(".//Version")
license_text = (root / "LICENSE.txt").read_bytes()
if not license_text.strip():
    raise ValueError("LICENSE.txt must contain the proprietary terms")
versions.update({p.stem: version for p in projects})


def dotnet(*args, cwd=root):
    subprocess.run(["dotnet", *args], cwd=cwd, check=True)


with tempfile.TemporaryDirectory() as temp:
    work = Path(temp)
    local = work / "feed"
    local.mkdir()
    refs = []
    for project in projects:
        dotnet("pack", project, "-c", "Release", "--no-build", "--no-restore",
               "-warnaserror", "-o", local)
        name = project.stem
        package = local / f"{name}.{version}.nupkg"
        with zipfile.ZipFile(package) as archive:
            spec = ET.fromstring(archive.read(name + ".nuspec"))
            licenses = spec.findall("./{*}metadata/{*}license")
            if (len(licenses) != 1 or licenses[0].get("type") != "file"
                    or licenses[0].text != "LICENSE.txt"
                    or archive.namelist().count("LICENSE.txt") != 1
                    or archive.read("LICENSE.txt") != license_text):
                raise ValueError(f"{name}: expected the repository LICENSE.txt and file license metadata")
        deps = {d.get("id"): d.get("version") for d in spec.findall(".//{*}dependency")}
        source = ET.parse(project)
        required = {r.get("Include") for r in source.iter("PackageReference")
                    if r.get("PrivateAssets") != "all"}
        required.update(Path(r.get("Include").replace(chr(92), "/")).stem
                        for r in source.iter("ProjectReference"))
        if name.endswith(".Security"):
            required.add("Microsoft.Bcl.Cryptography")
        if not required <= deps.keys() or any(versions.get(k) != v for k, v in deps.items()):
            raise ValueError(f"{name} dependency mismatch: {deps}, expected {required}")
        shutil.copy2(package, feed)
        refs.append(f'<PackageReference Include="{name}" Version="[{version}]" />')

    shutil.copy2(root / "global.json", work)
    (work / "NuGet.Config").write_text(f"""<configuration>
      <packageSources><clear/>
        <add key="local" value={quoteattr(str(local))}/>
        <add key="public" value="https://api.nuget.org/v3/index.json"/>
      </packageSources>
      <packageSourceMapping>
        <packageSource key="local"><package pattern="ChowkBeram.Common.*"/></packageSource>
        <packageSource key="public"><package pattern="*"/></packageSource>
      </packageSourceMapping>
    </configuration>""")
    (work / "Smoke.csproj").write_text(f"""<Project Sdk="Microsoft.NET.Sdk.Web">
      <PropertyGroup>
        <TargetFramework>net10.0</TargetFramework>
        <ImplicitUsings>enable</ImplicitUsings>
        <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
        <NuGetAuditMode>all</NuGetAuditMode>
      </PropertyGroup>
      <ItemGroup>{''.join(refs)}</ItemGroup>
    </Project>""")
    (work / "Program.cs").write_text("""
using ChowkBeram.Common.Core.Primitives;
using ChowkBeram.Common.Security;
using ChowkBeram.Common.Web;
using ChowkBeram.Common.Http;
using ChowkBeram.Common.Observability;
var builder = WebApplication.CreateBuilder();
builder.Configuration["Security:Jwt:Authority"] = "https://issuer.example.invalid";
builder.Configuration["Security:Jwt:Audience"] = "smoke";
builder.Services.AddChowkBeramSecurity(builder.Configuration)
    .AddChowkBeramWeb().AddChowkBeramHttp().AddChowkBeramObservability("smoke");
await using var app = builder.Build();
using var client = app.Services.GetRequiredService<IHttpClientFactory>().CreateClient();
if (!Result.Success(42).IsSuccess) throw new InvalidOperationException();
Console.WriteLine("Consumer passed");
""")
    dotnet("restore", "--configfile", "NuGet.Config", "--packages", work / "cache",
           "--no-http-cache", cwd=work)
    assets = json.loads((work / "obj/project.assets.json").read_text(encoding="utf-8-sig"))
    for project in projects:
        if f"{project.stem}/{version}" not in assets["libraries"]:
            raise ValueError(f"Missing local package {project.stem}")
    dotnet("run", "--no-restore", "-c", "Release", cwd=work)
    print(f"Verified {len(refs)} packages")
