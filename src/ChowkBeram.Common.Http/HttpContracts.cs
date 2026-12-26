using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace ChowkBeram.Common.Http;

public interface IOutboundRequest
{
    Uri Uri { get; }
    HttpMethod Method { get; }
}

public static class HttpServiceCollectionExtensions
{
    public static IServiceCollection AddChowkBeramHttp(this IServiceCollection services)
    {
        services.ConfigureHttpClientDefaults(builder =>
            builder.AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods()));
        return services;
    }
}
