using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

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
    public static IServiceCollection AddChowkBeramSecurity(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        return services;
    }
}
