using System.Net;
using ChowkBeram.Common.Http;
using Microsoft.Extensions.DependencyInjection;

namespace ChowkBeram.Common.Tests;

public sealed class HttpTests
{
    [Theory]
    [InlineData("POST", 1, HttpStatusCode.ServiceUnavailable)]
    [InlineData("GET", 2, HttpStatusCode.OK)]
    public async Task RetriesOnlySafeRequests(string method, int calls, HttpStatusCode expected)
    {
        var handler = new UnavailableHandler();
        var services = new ServiceCollection();
        services.AddChowkBeramHttp();
        services.ConfigureHttpClientDefaults(builder =>
            builder.ConfigurePrimaryHttpMessageHandler(() => handler));

        using var provider = services.BuildServiceProvider();
        using var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri("https://example.test/"));
        using var response = await client.SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(calls, handler.Calls);
    }

    private sealed class UnavailableHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            var response = new HttpResponseMessage(Calls == 1 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK);
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMilliseconds(1));
            return Task.FromResult(response);
        }
    }
}
