using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace ChowkBeram.Common.Localization;

public static class LocalizationServiceCollectionExtensions
{
    public static IServiceCollection AddChowkBeramLocalization(this IServiceCollection services)
    {
        services.AddLocalization();
        return services;
    }

    public static IApplicationBuilder UseChowkBeramLocalization(this IApplicationBuilder app)
    {
        app.UseRequestLocalization();
        return app;
    }
}
