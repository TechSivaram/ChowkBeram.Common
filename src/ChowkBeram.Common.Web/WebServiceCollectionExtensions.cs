using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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
                context.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;
                if (httpContext.Request.Headers.TryGetValue(CorrelationIdMiddleware.HeaderName, out var correlationId))
                    context.ProblemDetails.Extensions["correlationId"] = correlationId.ToString();
            };
        });
        services.AddHealthChecks();
        return services;
    }

    public static IApplicationBuilder UseChowkBeramWeb(this IApplicationBuilder app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        return app;
    }
}

internal sealed partial class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var supplied = context.Request.Headers[HeaderName];
        var correlationId = supplied.Count == 1 && supplied[0] is { Length: > 0 and <= 64 } value &&
            value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')
            ? value : Guid.NewGuid().ToString("N");
        context.Request.Headers[HeaderName] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
            ["TraceId"] = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier
        });
        var start = Stopwatch.GetTimestamp();
        await next(context);
        Completed(logger, context.Request.Method, context.Response.StatusCode,
            Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }

    [LoggerMessage(1001, LogLevel.Information, "HTTP {Method} returned {StatusCode} in {ElapsedMs} ms")]
    private static partial void Completed(ILogger logger, string method, int statusCode, double elapsedMs);
}
