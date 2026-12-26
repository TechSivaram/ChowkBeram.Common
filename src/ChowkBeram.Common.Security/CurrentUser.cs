using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace ChowkBeram.Common.Security;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    /// <summary>Use the pair (Issuer, Subject) as the external identity.</summary>
    string? Issuer { get; }
    string? Subject { get; }
    /// <summary>Alias for Subject. Only unique within the issuer.</summary>
    string? Id { get; }
    string? Email { get; }
}

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsIdentity? Identity => accessor.HttpContext?.User.Identities.FirstOrDefault(i => i.IsAuthenticated);
    public bool IsAuthenticated => Identity is not null;
    public string? Issuer => Identity?.FindFirst("iss")?.Value;
    public string? Subject => Identity?.FindFirst("sub")?.Value;
    public string? Id => Subject;
    public string? Email => Identity?.FindFirst("email")?.Value;
}

public static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddChowkBeramSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var jwt = configuration.GetRequiredSection("Security:Jwt")
            .Get<JwtOptions>(options => options.ErrorOnUnknownConfiguration = true);
        if (jwt is null || !Https(jwt.Authority) ||
            (jwt.MetadataAddress != null && !Https(jwt.MetadataAddress)) ||
            !Atom(jwt.Audience) || !Atom(jwt.RoleClaim) || !Atom(jwt.ScopeClaim) ||
            string.Equals(jwt.RoleClaim, jwt.ScopeClaim, StringComparison.OrdinalIgnoreCase) || jwt.ClockSkewSeconds is < 0 or > 120 ||
            (jwt.AccessTokenClaim != null && (!Atom(jwt.AccessTokenClaim) || !Atom(jwt.AccessTokenValue) ||
                jwt.AccessTokenClaim is "iss" or "sub" or "aud" or "email" or "exp" ||
                jwt.AccessTokenClaim == jwt.ScopeClaim || jwt.AccessTokenClaim == jwt.RoleClaim)) ||
            (jwt.AccessTokenClaim == null && jwt.AccessTokenValue != null))
            throw new InvalidOperationException("Invalid Security:Jwt settings or access token discriminator.");

        var policies = ReadPolicies(configuration.GetSection("Security:Policies"), jwt);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = jwt.Authority;
                if (jwt.MetadataAddress != null) options.MetadataAddress = jwt.MetadataAddress;
                options.RequireHttpsMetadata = true;
                options.RefreshOnIssuerKeyNotFound = true;
                options.MapInboundClaims = false;
                options.SaveToken = false;
                options.IncludeErrorDetails = false;
                options.Audience = jwt.Audience;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    // Discovery metadata must never expand the configured issuer boundary.
                    IssuerValidator = (issuer, _, _) => issuer == jwt.Authority
                        ? issuer : throw new SecurityTokenInvalidIssuerException(),
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    IgnoreTrailingSlashWhenValidatingAudience = false,
                    RequireSignedTokens = true,
                    ValidateIssuerSigningKey = true,
                    RequireExpirationTime = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(jwt.ClockSkewSeconds),
                    NameClaimType = "sub",
                    RoleClaimType = jwt.RoleClaim,
                    ValidTypes = jwt.AccessTokenClaim == null ? ["at+jwt", "application/at+jwt"] : null
                };
                options.Events.OnTokenValidated = context =>
                {
                    var principal = context.Principal;
                    if (principal?.FindAll("sub").ToArray() is not [var subject] ||
                        string.IsNullOrWhiteSpace(subject.Value) ||
                        (jwt.AccessTokenClaim != null && !principal.FindAll(jwt.AccessTokenClaim)
                            .Select(c => c.Value).SequenceEqual([jwt.AccessTokenValue])))
                        context.Fail("Missing subject or incorrect token purpose.");
                    return Task.CompletedTask;
                };
            });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = options.DefaultPolicy;
            foreach (var policy in policies)
                options.AddPolicy(policy.Key, policy.Value);
        });
        return services;
    }

    private static bool Https(string value) => Atom(value) &&
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.UserInfo.Length == 0 && uri.Fragment.Length == 0 && uri.Query.Length == 0;

    private static bool Atom(string? value) => !string.IsNullOrWhiteSpace(value) &&
        !value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c));

    private static Dictionary<string, AuthorizationPolicy> ReadPolicies(IConfigurationSection section, JwtOptions jwt)
    {
        var result = new Dictionary<string, AuthorizationPolicy>(StringComparer.OrdinalIgnoreCase);
        if (section.Value != null) throw InvalidPolicy();
        foreach (var policy in section.GetChildren())
        {
            var builder = new AuthorizationPolicyBuilder().RequireAuthenticatedUser();
            var groups = policy.GetChildren().ToArray();
            if (!Atom(policy.Key) || policy.Key.Contains(',') || policy.Value != null || groups.Length == 0)
                throw InvalidPolicy();
            foreach (var group in groups)
            {
                var values = new List<string>();
                foreach (var entry in group.GetChildren())
                {
                    if (entry.Key != values.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) ||
                        entry.GetChildren().Any() || entry.Value is not string value || !Atom(value))
                        throw InvalidPolicy();
                    values.Add(value);
                }
                if (group.Value != null || values.Count == 0) throw InvalidPolicy();
                switch (group.Key)
                {
                    case "Roles":
                        if (values.Any(role => role.Contains(','))) throw InvalidPolicy();
                        builder.RequireRole(values);
                        break;
                    case "Scopes":
                        if (values.Any(scope => scope.Any(c => c is < '!' or > '~' or '"' or '\\'))) throw InvalidPolicy();
                        builder.RequireAssertion(context => values.All(scope => context.User.FindAll(jwt.ScopeClaim)
                            .Any(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(scope, StringComparer.Ordinal))));
                        break;
                    case "RequiredClaims":
                        foreach (var value in values)
                        {
                            var pair = value.Split('=');
                            if (pair.Length != 2 || !Atom(pair[0]) || !Atom(pair[1]) ||
                                string.Equals(pair[0], jwt.ScopeClaim, StringComparison.OrdinalIgnoreCase))
                                throw InvalidPolicy();
                            builder.RequireClaim(pair[0], pair[1]);
                        }
                        break;
                    default:
                        throw InvalidPolicy();
                }
            }
            result.Add(policy.Key, builder.Build());
        }
        return result;
    }

    private static InvalidOperationException InvalidPolicy() => new("Invalid Security:Policies requirement.");
}

public sealed class JwtOptions
{
    public string Authority { get; set; } = "";
    public string Audience { get; set; } = "";
    public string? MetadataAddress { get; set; }
    public string RoleClaim { get; set; } = "roles";
    public string ScopeClaim { get; set; } = "scope";
    public string? AccessTokenClaim { get; set; }
    public string? AccessTokenValue { get; set; }
    public int ClockSkewSeconds { get; set; } = 30;
}
