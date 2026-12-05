using System.Diagnostics;
using Shopera.Api.Observability;

namespace Shopera.Api.CrossCutting;

/// <summary>
/// Records low-cardinality HTTP metrics and enriches the current trace activity.
/// Raw URLs, query strings, user IDs and request payloads are deliberately excluded.
/// </summary>
public sealed class RequestMetricsMiddleware(RequestDelegate next, ILogger<RequestMetricsMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/health"))
        {
            await next(context);
            return;
        }

        var startedAt = Stopwatch.GetTimestamp();
        Exception? failure = null;

        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            failure = exception;
            throw;
        }
        finally
        {
            var elapsedMilliseconds = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            var statusCode = context.Response.StatusCode;
            var method = context.Request.Method;
            var status = statusCode.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var tags = new TagList
            {
                { "http.request.method", method },
                { "http.response.status_code", statusCode }
            };

            ShoperaDiagnostics.Requests.Add(1, tags);
            ShoperaDiagnostics.RequestDuration.Record(elapsedMilliseconds, tags);

            if (failure is not null || statusCode >= StatusCodes.Status500InternalServerError)
                ShoperaDiagnostics.RequestFailures.Add(1, tags);

            if (statusCode == StatusCodes.Status429TooManyRequests)
                ShoperaDiagnostics.RateLimitRejections.Add(1, tags);

            Activity.Current?.SetTag("http.response.status_code", statusCode);
            Activity.Current?.SetTag("shopera.correlation_id", context.TraceIdentifier);

            logger.LogDebug(
                "Request metrics recorded for {Method} with status {StatusCode} in {ElapsedMilliseconds} ms",
                method, statusCode, elapsedMilliseconds);
        }
    }
}
