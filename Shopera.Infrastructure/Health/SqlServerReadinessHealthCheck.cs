using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shopera.Infrastructure.Persistence;

namespace Shopera.Infrastructure.Health;

/// <summary>
/// Readiness check for the relational store. It returns only a generic status;
/// connection details and exception text are never exposed by the health endpoint.
/// </summary>
public sealed class SqlServerReadinessHealthCheck(IServiceScopeFactory scopeFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy("Relational database is reachable.")
                : HealthCheckResult.Unhealthy("Relational database is unavailable.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return HealthCheckResult.Unhealthy("Relational database is unavailable.");
        }
    }
}
