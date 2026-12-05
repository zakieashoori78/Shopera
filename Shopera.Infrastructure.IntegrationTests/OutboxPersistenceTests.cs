using Microsoft.EntityFrameworkCore;
using Shopera.Application.Interfaces.Persistence;
using Shopera.Domain.Entities;
using Shopera.Infrastructure.Persistence;
using Shopera.Testing;
using Xunit;

namespace Shopera.Infrastructure.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class OutboxPersistenceTests(SqlServerFixture sqlServer)
{
    [Fact]
    public async Task SaveChanges_PersistsDomainEventAndClearsItAfterSuccessfulSave()
    {
        var connectionString = await sqlServer.CreateDatabaseAsync();
        await using var context = SqlServerFixture.CreateContext(connectionString);

        var product = Product.Create("Keyboard", "Mechanical keyboard", 90m, 10);
        product.ChangeStock(8);
        context.Products.Add(product);

        await context.SaveChangesAsync();

        Assert.Empty(product.DomainEvents);
        var message = await context.OutboxMessages.SingleAsync();
        Assert.Equal("Shopera.Domain.Events.ProductStockChangedDomainEvent", message.EventType);
        Assert.Contains("\"previousstock\":10", message.Payload.ToLowerInvariant());
        Assert.Contains("\"currentstock\":8", message.Payload.ToLowerInvariant());
    }

    [Fact]
    public async Task TransactionalSave_DoesNotDuplicateOutboxAndClearsEventsOnlyAfterCommit()
    {
        var connectionString = await sqlServer.CreateDatabaseAsync();
        await using var context = SqlServerFixture.CreateContext(connectionString);
        var unitOfWork = new UnitOfWork(context);

        var product = Product.Create("Mouse", "Wireless mouse", 25m, 5);
        product.ChangeStock(4);
        context.Products.Add(product);

        await using (var transaction = await unitOfWork.BeginTransactionAsync())
        {
            await unitOfWork.SaveChangesAsync();
            Assert.Single(product.DomainEvents);

            await unitOfWork.SaveChangesAsync();
            Assert.Single(await context.OutboxMessages.ToListAsync());

            await transaction.CommitAsync();
        }

        Assert.Empty(product.DomainEvents);
        Assert.Single(await context.OutboxMessages.ToListAsync());
    }

    [Fact]
    public async Task Rollback_DoesNotPersistAggregateOrOutboxAndRetainsDomainEventOnAggregate()
    {
        var connectionString = await sqlServer.CreateDatabaseAsync();
        Product product = Product.Create("Headset", "USB headset", 45m, 3);
        product.ChangeStock(2);

        await using (var context = SqlServerFixture.CreateContext(connectionString))
        {
            var unitOfWork = new UnitOfWork(context);
            context.Products.Add(product);

            await using var transaction = await unitOfWork.BeginTransactionAsync();
            await unitOfWork.SaveChangesAsync();
            await transaction.RollbackAsync();

            Assert.Single(product.DomainEvents);
        }

        await using var verificationContext = SqlServerFixture.CreateContext(connectionString);
        Assert.Equal(0, await verificationContext.Products.CountAsync());
        Assert.Equal(0, await verificationContext.OutboxMessages.CountAsync());
    }
}
