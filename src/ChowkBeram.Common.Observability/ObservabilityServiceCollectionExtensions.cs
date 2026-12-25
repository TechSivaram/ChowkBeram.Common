using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Microsoft.Extensions.DependencyInjection;

namespace ChowkBeram.Common.Observability;

public static class ObservabilityServiceCollectionExtensions
{
    public static IServiceCollection AddChowkBeramObservability(
        this IServiceCollection services,
        string serviceName,
        Action<TracerProviderBuilder>? configureTracing = null,
        Action<MeterProviderBuilder>? configureMetrics = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);
        var resource = ResourceBuilder.CreateDefault().AddService(serviceName);
        var openTelemetry = services.AddOpenTelemetry().ConfigureResource(r => r.AddService(serviceName));

        openTelemetry.WithTracing(tracing =>
        {
            tracing.SetResourceBuilder(resource)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation();
            configureTracing?.Invoke(tracing);
        });

        openTelemetry.WithMetrics(metrics =>
        {
            metrics.SetResourceBuilder(resource)
                .AddAspNetCoreInstrumentation()
                .AddRuntimeInstrumentation();
            configureMetrics?.Invoke(metrics);
        });
        return services;
    }
}
