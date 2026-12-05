using Shopera.Testing;
using Xunit;

namespace Shopera.Infrastructure.IntegrationTests;

[CollectionDefinition("SQL Server integration", DisableParallelization = true)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SQL Server integration";
}
