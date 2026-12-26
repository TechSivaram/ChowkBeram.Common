using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace ChowkBeram.Common.Observability;

public static class ObservabilityServiceCollectionExtensions
{
    public static IServiceCollection AddChowkBeramObservability(
        this IServiceCollection services,
        string serviceName,
        IConfiguration? configuration = null,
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
            if (configuration?.GetValue<bool>("Observability:Otlp:Enabled") == true)
                tracing.AddOtlpExporter(options => SetOtlpEndpoint(options, configuration));
            configureTracing?.Invoke(tracing);
        });

        openTelemetry.WithMetrics(metrics =>
        {
            metrics.SetResourceBuilder(resource)
                .AddAspNetCoreInstrumentation()
                .AddRuntimeInstrumentation();
            if (configuration?.GetValue<bool>("Observability:Otlp:Enabled") == true)
                metrics.AddOtlpExporter(options => SetOtlpEndpoint(options, configuration));
            configureMetrics?.Invoke(metrics);
        });
        return services;
    }

    private static void SetOtlpEndpoint(OpenTelemetry.Exporter.OtlpExporterOptions options, IConfiguration configuration)
    {
        var endpoint = configuration["Observability:Otlp:Endpoint"];
        if (!string.IsNullOrWhiteSpace(endpoint)) options.Endpoint = new Uri(endpoint);
    }
}
