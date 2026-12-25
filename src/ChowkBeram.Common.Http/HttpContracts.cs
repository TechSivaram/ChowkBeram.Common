using Microsoft.Extensions.DependencyInjection;

namespace ChowkBeram.Common.Http;

public interface IOutboundRequest
{
    Uri Uri { get; }
    HttpMethod Method { get; }
}

public static class HttpServiceCollectionExtensions
{
    public static IServiceCollection AddChowkBeramHttp(this IServiceCollection services) => services.AddHttpClient();
}
