using System.Diagnostics;
using System.Diagnostics.Metrics;
using ChowkBeram.Common.Observability;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace ChowkBeram.Common.Tests;

public sealed partial class ObservabilityTests
{
    [Fact]
    public async Task HostRecordsStructuredLogsWithTraceAndSpan()
    {
        const string name = "tests.telemetry";
        var builder = Host.CreateApplicationBuilder();
        using var recorder = new Recorder();
        using var exporter = new MetricSink();
        using var reader = new BaseExportingMetricReader(exporter);
        builder.Services.AddChowkBeramObservability(name, builder.Configuration,
            tracing => tracing.AddSource(name), metrics => metrics.AddMeter(name).AddReader(reader));
        builder.Logging.AddOpenTelemetry(options => options.AddProcessor(recorder));
        using var host = builder.Build();
        await host.StartAsync();
        using var source = new ActivitySource(name);
        using var meter = new Meter(name);
        var counter = meter.CreateCounter<int>("requests");
        Assert.True(counter.Enabled);
        counter.Add(1);
        Assert.True(reader.Collect());
        Assert.Equal(1, exporter.Requests);
        using var activity = source.StartActivity("request");
        Assert.NotNull(activity);
        var logger = host.Services.GetRequiredService<ILogger<ObservabilityTests>>();
        Recorded(logger, 201);
        Assert.Equal(activity.TraceId, recorder.TraceId);
        Assert.Equal(activity.SpanId, recorder.SpanId);
        Assert.Equal(201, recorder.Status);
        await host.StopAsync();
    }

    [LoggerMessage(7201, LogLevel.Information, "Completed with {Status}")]
    private static partial void Recorded(ILogger logger, int status);

    private sealed class MetricSink : BaseExporter<Metric>
    {
        public long Requests { get; private set; }

        public override ExportResult Export(in Batch<Metric> batch)
        {
            foreach (var metric in batch)
                if (metric.Name == "requests")
                    foreach (ref readonly var point in metric.GetMetricPoints())
                        Requests = point.GetSumLong();
            return ExportResult.Success;
        }
    }

    private sealed class Recorder : BaseProcessor<LogRecord>
    {
        public ActivityTraceId TraceId { get; private set; }
        public ActivitySpanId SpanId { get; private set; }
        public object? Status { get; private set; }

        public override void OnEnd(LogRecord data)
        {
            if (data.EventId.Id != 7201) return;
            TraceId = data.TraceId;
            SpanId = data.SpanId;
            Status = data.Attributes?.Single(p => p.Key == "Status").Value;
        }
    }
}
