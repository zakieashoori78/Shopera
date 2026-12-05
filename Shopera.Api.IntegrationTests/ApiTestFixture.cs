using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;
using Shopera.Testing;
using Xunit;

namespace Shopera.Api.IntegrationTests;

public sealed class ApiTestFixture : IAsyncLifetime
{
    private readonly SqlServerFixture _sqlServer = new();
    private WebApplicationFactory<Program>? _factory;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _sqlServer.InitializeAsync();
        var connectionString = await _sqlServer.CreateDatabaseAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) =>
            {
                var values = new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = connectionString,
                    ["Jwt:Issuer"] = "Shopera.IntegrationTests",
                    ["Jwt:Audience"] = "Shopera.IntegrationTests.Client",
                    ["Jwt:Key"] = "Shopera-Integration-Test-Key-Only-Not-For-Production-2026!",
                    ["Jwt:ExpireMinutes"] = "30",
                    ["Cors:AllowedOrigins:0"] = "https://localhost"
                };
                configuration.AddInMemoryCollection(values);
            });
        });

        Client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_factory is not null)
            await _factory.DisposeAsync();
        await _sqlServer.DisposeAsync();
    }
}
