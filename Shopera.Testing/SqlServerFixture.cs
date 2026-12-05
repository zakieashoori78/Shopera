
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Shopera.Infrastructure.Persistence;
using Testcontainers.MsSql;
using Xunit;

namespace Shopera.Testing;

/// <summary>
/// Docker-backed SQL Server fixture.
/// Tests use the real SQL Server provider instead of EF InMemory.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder(
        "mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("Shopera_Test_Only_2026!Strong")
        .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
    }

    public async Task<string> CreateDatabaseAsync(
        CancellationToken cancellationToken = default)
    {
        var databaseName = $"ShoperaTest_{Guid.NewGuid():N}";

        var masterConnection = new SqlConnectionStringBuilder(
            _container.GetConnectionString())
        {
            InitialCatalog = "master",
            TrustServerCertificate = true
        }.ConnectionString;

        await using (var connection = new SqlConnection(masterConnection))
        {
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();

            command.CommandText = $"CREATE DATABASE [{databaseName}]";

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        var connectionString = new SqlConnectionStringBuilder(
            _container.GetConnectionString())
        {
            InitialCatalog = databaseName,
            TrustServerCertificate = true
        }.ConnectionString;

        await using var context = CreateContext(connectionString);

        await context.Database.MigrateAsync(cancellationToken);

        return connectionString;
    }

    public static ApplicationDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}
