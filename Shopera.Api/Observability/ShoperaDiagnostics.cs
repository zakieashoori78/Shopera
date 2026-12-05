using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Shopera.Api.Observability;

/// <summary>
/// Stable, low-cardinality diagnostics instruments. OpenTelemetry .NET
/// auto-instrumentation or an in-process MeterProvider can export these instruments.
/// </summary>
public static class ShoperaDiagnostics
{
    public const string InstrumentationName = "Shopera.Api";
    public static readonly ActivitySource ActivitySource = new(InstrumentationName);
    public static readonly Meter Meter = new(InstrumentationName, "1.0.0");

    public static readonly Counter<long> Requests =
        Meter.CreateCounter<long>("shopera.http.server.requests", unit: "{request}");

    public static readonly Histogram<double> RequestDuration =
        Meter.CreateHistogram<double>("shopera.http.server.request.duration", unit: "ms");

    public static readonly Counter<long> RequestFailures =
        Meter.CreateCounter<long>("shopera.http.server.request.failures", unit: "{request}");

    public static readonly Counter<long> RateLimitRejections =
        Meter.CreateCounter<long>("shopera.http.server.rate_limit.rejections", unit: "{request}");
}
