using ChowkBeram.Common.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace ChowkBeram.Common.Tests;

public sealed class HttpTests
{
    [Fact]
    public async Task DefaultClientDoesNotRetryPostOnServiceUnavailable()
    {
        var handler = new UnavailableHandler();
        var services = new ServiceCollection();
        services.AddChowkBeramHttp();
        services.ConfigureHttpClientDefaults(builder =>
            builder.ConfigurePrimaryHttpMessageHandler(() => handler));

        using var provider = services.BuildServiceProvider();
        using var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient();
        using var response = await client.PostAsync(new Uri("https://example.test/"), null);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(1, handler.Calls);
    }

    private sealed class UnavailableHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }
    }
}
