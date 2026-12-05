using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shopera.Application.Interfaces.Events;
using Shopera.Domain.Common;
using Shopera.Domain.Events;
using Shopera.Infrastructure.Persistence;
using Shopera.Infrastructure.Persistence.Outbox;
using Shopera.Testing;
using Xunit;

namespace Shopera.Infrastructure.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public sealed class OutboxProcessorTests(SqlServerFixture sqlServer)
{
    [Fact]
    public async Task ProcessBatch_DispatchesAllowListedEventAndMarksItProcessed()
    {
        var connectionString = await sqlServer.CreateDatabaseAsync();
        await using var context = SqlServerFixture.CreateContext(connectionString);
        var domainEvent = new ProductStockChangedDomainEvent(42, 10, 9, DateTime.UtcNow);
        var payload = JsonSerializer.Serialize(domainEvent, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var message = OutboxMessage.Create(
            typeof(ProductStockChangedDomainEvent).FullName!,
            payload,
            domainEvent.OccurredOnUtc);
        context.OutboxMessages.Add(message);
        await context.SaveChangesAsync();

        var dispatcher = new RecordingDispatcher();
        var processor = new OutboxMessageProcessor(
            context,
            new DomainEventTypeRegistry(),
            dispatcher,
            Options.Create(new OutboxProcessingOptions()),
            NullLogger<OutboxMessageProcessor>.Instance);

        var processed = await processor.ProcessBatchAsync();

        Assert.Equal(1, processed);
        Assert.Equal(1, dispatcher.DispatchCount);
        context.ChangeTracker.Clear();
        var stored = await context.OutboxMessages.SingleAsync();
        Assert.NotNull(stored.ProcessedOnUtc);
        Assert.Null(stored.LockId);
        Assert.Null(stored.LockedUntilUtc);
        Assert.Equal(0, stored.RetryCount);
    }

    [Fact]
    public async Task ProcessBatch_DeadLettersEventTypesOutsideTheAllowList()
    {
        var connectionString = await sqlServer.CreateDatabaseAsync();
        await using var context = SqlServerFixture.CreateContext(connectionString);
        context.OutboxMessages.Add(OutboxMessage.Create(
            "System.IO.FileInfo",
            "{}",
            DateTime.UtcNow));
        await context.SaveChangesAsync();

        var processor = new OutboxMessageProcessor(
            context,
            new DomainEventTypeRegistry(),
            new RecordingDispatcher(),
            Options.Create(new OutboxProcessingOptions { MaxRetryCount = 1 }),
            NullLogger<OutboxMessageProcessor>.Instance);

        var processed = await processor.ProcessBatchAsync();

        Assert.Equal(0, processed);
        context.ChangeTracker.Clear();
        var stored = await context.OutboxMessages.SingleAsync();
        Assert.NotNull(stored.DeadLetteredOnUtc);
        Assert.Equal(1, stored.RetryCount);
        Assert.Contains("not allow-listed", (stored.LastError ?? string.Empty).ToLowerInvariant());
    }

    [Fact]
    public async Task TwoWorkers_ClaimAndDispatchTheSameMessageOnlyOnce()
    {
        var connectionString = await sqlServer.CreateDatabaseAsync();
        var domainEvent = new ProductStockChangedDomainEvent(99, 7, 6, DateTime.UtcNow);
        var payload = JsonSerializer.Serialize(domainEvent, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        await using (var seedContext = SqlServerFixture.CreateContext(connectionString))
        {
            seedContext.OutboxMessages.Add(OutboxMessage.Create(
                typeof(ProductStockChangedDomainEvent).FullName!,
                payload,
                domainEvent.OccurredOnUtc));
            await seedContext.SaveChangesAsync();
        }

        await using var firstContext = SqlServerFixture.CreateContext(connectionString);
        await using var secondContext = SqlServerFixture.CreateContext(connectionString);
        var firstDispatcher = new RecordingDispatcher();
        var secondDispatcher = new RecordingDispatcher();

        var firstProcessor = new OutboxMessageProcessor(
            firstContext, new DomainEventTypeRegistry(), firstDispatcher,
            Options.Create(new OutboxProcessingOptions()), NullLogger<OutboxMessageProcessor>.Instance);
        var secondProcessor = new OutboxMessageProcessor(
            secondContext, new DomainEventTypeRegistry(), secondDispatcher,
            Options.Create(new OutboxProcessingOptions()), NullLogger<OutboxMessageProcessor>.Instance);

        await Task.WhenAll(
            firstProcessor.ProcessBatchAsync(),
            secondProcessor.ProcessBatchAsync());

        Assert.Equal(1, firstDispatcher.DispatchCount + secondDispatcher.DispatchCount);
        await using var verificationContext = SqlServerFixture.CreateContext(connectionString);
        var stored = await verificationContext.OutboxMessages.SingleAsync();
        Assert.NotNull(stored.ProcessedOnUtc);
        Assert.Null(stored.LockId);
    }

    private sealed class RecordingDispatcher : IDomainEventDispatcher
    {
        public int DispatchCount { get; private set; }

        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DispatchCount++;
            return Task.CompletedTask;
        }
    }
}
