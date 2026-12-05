using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shopera.Infrastructure.Seed;

namespace Shopera.Infrastructure;

/// <summary>Runs infrastructure-owned startup initialization without leaking Identity into the API host.</summary>
public static class InfrastructureInitializer
{
    public static async Task InitializeInfrastructureAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        cancellationToken.ThrowIfCancellationRequested();

        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        await RoleSeeder.SeedAsync(roleManager);
    }
}
