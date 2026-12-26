using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Diagnostics;

namespace ChowkBeram.Common.Web;

public static class WebServiceCollectionExtensions
{
    public static IServiceCollection AddChowkBeramWeb(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                var httpContext = context.HttpContext;
                context.ProblemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;
                if (httpContext.Request.Headers.TryGetValue(CorrelationIdMiddleware.HeaderName, out var correlationId))
                    context.ProblemDetails.Extensions["correlationId"] = correlationId.ToString();
            };
        });
        services.AddHealthChecks();
        return services;
    }

    public static IApplicationBuilder UseChowkBeramWeb(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseStatusCodePages();
        return app;
    }
}

internal sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var supplied) && !string.IsNullOrWhiteSpace(supplied)
            ? supplied.ToString()
            : Guid.NewGuid().ToString("n");
        context.Request.Headers[HeaderName] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;
        await next(context);
    }
}
