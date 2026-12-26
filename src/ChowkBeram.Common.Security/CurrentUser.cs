using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace ChowkBeram.Common.Security;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    string? Id { get; }
    string? Email { get; }
}

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal Principal => accessor.HttpContext?.User ?? new ClaimsPrincipal();
    public bool IsAuthenticated => Principal.Identity?.IsAuthenticated == true;
    public string? Id => Principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? Principal.FindFirstValue("sub");
    public string? Email => Principal.FindFirstValue(ClaimTypes.Email) ?? Principal.FindFirstValue("email");
}

public static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddChowkBeramSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwt.Issuer) || string.IsNullOrWhiteSpace(jwt.Audience) || string.IsNullOrWhiteSpace(jwt.SigningKey))
            throw new InvalidOperationException("Security:Jwt must configure Issuer, Audience, and SigningKey.");
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = jwt.RequireHttpsMetadata;
                options.SaveToken = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true, ValidIssuer = jwt.Issuer,
                    ValidateAudience = true, ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(jwt.ClockSkewSeconds)
                };
            });
        services.AddAuthorization(options =>
        {
            foreach (var policy in configuration.GetSection("Security:Policies").GetChildren())
            {
                var requiredClaims = policy.GetSection("RequiredClaims").Get<string[]>() ?? [];
                options.AddPolicy(policy.Key, builder =>
                {
                    builder.RequireAuthenticatedUser();
                    foreach (var claim in requiredClaims)
                    {
                        var separator = claim.IndexOf('=');
                        if (separator > 0) builder.RequireClaim(claim[..separator], claim[(separator + 1)..]);
                    }
                });
            }
        });
        return services;
    }
}

public sealed class JwtOptions
{
    public const string SectionName = "Security:Jwt";
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;
    public bool RequireHttpsMetadata { get; set; } = true;
    public int ClockSkewSeconds { get; set; } = 30;
}
