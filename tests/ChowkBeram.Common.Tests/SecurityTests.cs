using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using ChowkBeram.Common.Security;
using ChowkBeram.Common.Web;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ChowkBeram.Common.Tests;

public sealed class SecurityTests
{
    private const string Authority = "https://issuer.example.test";
    private const string Audience = "test-api";

    private static Dictionary<string, string?> Settings() => new()
    {
        ["Security:Jwt:Authority"] = Authority,
        ["Security:Jwt:Audience"] = Audience,
        ["Security:Policies:Read:Scopes:0"] = "read",
        ["Security:Policies:Read:Roles:0"] = "reader",
        ["Security:Policies:Read:RequiredClaims:0"] = "tenant=test"
    };

    [Theory]
    [InlineData("Jwt:Authority", "http://issuer.test")]
    [InlineData("Jwt:MetadataAddress", "http://metadata.test")]
    [InlineData("Jwt:Audience", " ")]
    [InlineData("Jwt:AccessTokenClaim", "token_use")]
    [InlineData("Jwt:ClockSkewSeconds", "9999")]
    [InlineData("Policies:Read:RequiredClaims:0", "broken")]
    [InlineData("Policies:Read:RequiredClaims:0", "role=")]
    [InlineData("Policies:Read:Roles:0", "")]
    [InlineData("Policies:Read:Roles:0", "guest,reader")]
    [InlineData("Policies:Read:Scopes:0", "read write")]
    [InlineData("Policies:Read:Unknown:0", "oops")]
    [InlineData("Policies:Read:Scopes:2", "write")]
    public void RejectsInvalidConfiguration(string key, string value)
    {
        var settings = Settings();
        settings["Security:" + key] = value;
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddChowkBeramSecurity(config));
    }

    [Theory]
    [InlineData("Development", "http://localhost:3000", true, null, true)]
    [InlineData("Development", "http://127.0.0.1:3000", true, null, true)]
    [InlineData("Development", "http://localhost:3000", false, null, false)]
    [InlineData("Production", "http://localhost:3000", true, null, false)]
    [InlineData("Staging", "http://localhost:3000", true, null, false)]
    [InlineData("Development", "http://example.test", true, null, false)]
    [InlineData("Development", "http://localhost:3000", true, "http://localhost:3001/discovery", false)]
    [InlineData("Development", "http://localhost:3000", true, "http://example.test/discovery", false)]
    public void RestrictsDevelopmentHttp(string environment, string authority, bool optIn, string? metadata, bool allowed)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        var settings = Settings();
        settings["Security:Jwt:Authority"] = authority;
        settings["Security:Jwt:AllowDevelopmentLoopbackHttp"] = optIn.ToString();
        if (metadata != null) settings["Security:Jwt:MetadataAddress"] = metadata;
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        if (!allowed)
        {
            Assert.Throws<InvalidOperationException>(() => builder.Services.AddChowkBeramSecurity(config, builder.Environment));
            return;
        }
        builder.Services.AddChowkBeramSecurity(config, builder.Environment);
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddChowkBeramSecurity(config));
    }

    private static async Task<WebApplication> StartAsync(Provider provider, bool purpose = false)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var settings = Settings();
        if (purpose)
        {
            settings["Security:Jwt:AccessTokenClaim"] = "token_use";
            settings["Security:Jwt:AccessTokenValue"] = "access";
        }
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddChowkBeramWeb();
        builder.Services.AddChowkBeramSecurity(builder.Configuration);
        builder.Services.Configure<JwtBearerOptions>("Bearer", options => options.BackchannelHttpHandler = provider);
        var app = builder.Build();
        app.UseChowkBeramWeb();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/", (ICurrentUser user) => user.Issuer + "/" + user.Subject).RequireAuthorization("Read");
        app.MapGet("/public", (ICurrentUser user) => user.IsAuthenticated).AllowAnonymous();
        app.MapGet("/error", () => Results.BadRequest()).AllowAnonymous();
        app.MapGet("/private", () => "private");
        await app.StartAsync();
        return app;
    }

    [Theory]
    [InlineData("valid", 200)]
    [InlineData("expired", 401)]
    [InlineData("future", 401)]
    [InlineData("no-exp", 401)]
    [InlineData("issuer", 401)]
    [InlineData("audience", 401)]
    [InlineData("signature", 401)]
    [InlineData("unsigned", 401)]
    [InlineData("missing", 401)]
    [InlineData("id", 401)]
    [InlineData("subject", 401)]
    [InlineData("scope", 403)]
    [InlineData("role", 403)]
    [InlineData("tenant", 403)]
    [InlineData("purpose-id", 401)]
    [InlineData("purpose-access", 200)]
    public async Task EnforcesBearerContract(string scenario, int status)
    {
        using var provider = new Provider();
        await using var app = await StartAsync(provider, scenario.StartsWith("purpose-", StringComparison.Ordinal));
        using var client = app.GetTestClient();
        if (scenario != "missing")
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", provider.Token(scenario));
        using var response = await client.GetAsync("/");
        Assert.Equal(status, (int)response.StatusCode);
        if (status == 200) Assert.Equal(Authority + "/alice", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RefreshesDiscoveryOnUnknownKey()
    {
        using var provider = new Provider();
        await using var app = await StartAsync(provider);
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", provider.Token("valid"));
        Assert.Equal(Authority + "/alice", await client.GetStringAsync("/"));
        provider.Rotate();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", provider.Token("valid"));
        using var first = await client.GetAsync("/");
        await provider.Refreshed.Task.WaitAsync(TimeSpan.FromSeconds(10));
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            using var response = await client.GetAsync("/", timeout.Token);
            if (response.IsSuccessStatusCode) break;
            await Task.Delay(50, timeout.Token);
        }
        Assert.True(provider.Discoveries >= 2);
    }

    [Fact]
    public async Task PublicRoutesAreExplicitAndAnonymousClaimsAreIgnored()
    {
        using var provider = new Provider();
        await using var app = await StartAsync(provider);
        using var client = app.GetTestClient();
        Assert.False(await client.GetFromJsonAsync<bool>("/public"));
        using var response = await client.GetAsync("/private");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var scope = app.Services.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "spoof"), new Claim("email", "spoof")]))
        };
        var current = scope.ServiceProvider.GetRequiredService<ICurrentUser>();
        Assert.Null(current.Email);
        Assert.Null(current.Id);
        accessor.HttpContext.User.AddIdentity(new ClaimsIdentity([new Claim("sub", "real")], "Bearer"));
        Assert.Equal("real", current.Subject);
        Assert.Null(current.Email);
        accessor.HttpContext = null;
    }

    [Theory]
    [InlineData("abc.1-_", true)]
    [InlineData("bad id", false)]
    [InlineData("12345678901234567890123456789012345678901234567890123456789012345", false)]
    [InlineData("duplicate", false)]
    public async Task ProblemDetailsUsesValidatedCorrelationAndActivity(string supplied, bool valid)
    {
        using var provider = new Provider();
        await using var app = await StartAsync(provider);
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Correlation-ID", supplied);
        if (supplied == "duplicate") client.DefaultRequestHeaders.Add("X-Correlation-ID", "other");
        using var response = await client.GetAsync("/error");
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = response.Headers.GetValues("X-Correlation-ID").Single();
        Assert.Equal(id, json.GetProperty("correlationId").GetString());
        if (valid) Assert.Equal(supplied, id);
        else Assert.True(Guid.TryParseExact(id, "N", out _));
        Assert.Matches("^[0-9a-f]{32}$", json.GetProperty("traceId").GetString());
    }

    private sealed class Provider : HttpMessageHandler
    {
        private readonly RSA _first = RSA.Create(2048);
        private readonly RSA _second = RSA.Create(2048);
        private bool _rotated;
        public int Discoveries { get; private set; }
        public TaskCompletionSource Refreshed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Rotate() => _rotated = true;
        private RSA Current => _rotated ? _second : _first;
        private string Kid => _rotated ? "next" : "initial";

        public string Token(string scenario)
        {
            var key = new RsaSecurityKey(scenario == "signature" ? _second : Current) { KeyId = Kid };
            var jwt = new JwtSecurityToken(
                scenario == "issuer" ? "other" : Authority,
                scenario == "audience" ? "other" : Audience,
                [
                    new Claim("sub", scenario == "subject" ? "" : "alice"),
                    new Claim("scope", scenario == "scope" ? "bread" : "write  read"),
                    new Claim("roles", scenario == "role" ? "guest" : "reader"),
                    new Claim("tenant", scenario == "tenant" ? "other" : "test"),
                    new Claim("token_use", scenario is "purpose-id" or "id" ? "id" : "access")
                ],
                scenario == "future" ? DateTime.UtcNow.AddMinutes(5) : null,
                scenario == "no-exp" ? null : DateTime.UtcNow.AddMinutes(scenario == "expired" ? -10 : 10),
                scenario == "unsigned" ? null : new SigningCredentials(key, SecurityAlgorithms.RsaSha256));
            jwt.Header["typ"] = scenario is "id" or "purpose-id" or "purpose-access" ? "JWT" : "at+jwt";
            return new JwtSecurityTokenHandler().WriteToken(jwt);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri?.AbsoluteUri == Authority + "/.well-known/openid-configuration")
            {
                Discoveries++;
                return Reply(new { issuer = Authority, jwks_uri = Authority + "/keys" });
            }
            Assert.Equal(Authority + "/keys", request.RequestUri?.AbsoluteUri);
            var rsa = Current.ExportParameters(false);
            var key = new { kty = "RSA", kid = Kid, use = "sig", n = Base64UrlEncoder.Encode(rsa.Modulus), e = Base64UrlEncoder.Encode(rsa.Exponent) };
            if (_rotated) Refreshed.TrySetResult();
            return Reply(new { keys = new[] { key } });
        }

        private static Task<HttpResponseMessage> Reply<T>(T body) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) });

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _first.Dispose();
                _second.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
