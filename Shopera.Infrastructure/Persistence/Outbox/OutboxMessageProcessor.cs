using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shopera.Application.Interfaces.Events;
using Shopera.Infrastructure.Persistence;

namespace Shopera.Infrastructure.Persistence.Outbox;

public sealed class OutboxMessageProcessor(
    ApplicationDbContext dbContext,
    DomainEventTypeRegistry eventTypeRegistry,
    IDomainEventDispatcher dispatcher,
    IOptions<OutboxProcessingOptions> options,
    ILogger<OutboxMessageProcessor> logger) : IOutboxMessageProcessor
{
    private readonly OutboxProcessingOptions _options = options.Value;

    public async Task<int> ProcessBatchAsync(CancellationToken cancellationToken = default)
    {
        ValidateOptions();
        var now = DateTime.UtcNow;
        var lockId = Guid.NewGuid();

        var candidateIds = await dbContext.OutboxMessages
            .AsNoTracking()
            .Where(message =>
                message.ProcessedOnUtc == null &&
                message.DeadLetteredOnUtc == null &&
                message.AvailableOnUtc <= now &&
                (message.LockedUntilUtc == null || message.LockedUntilUtc <= now))
            .OrderBy(message => message.OccurredOnUtc)
            .ThenBy(message => message.Id)
            .Select(message => message.Id)
            .Take(_options.BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var id in candidateIds)
        {
            await dbContext.OutboxMessages
                .Where(message =>
                    message.Id == id &&
                    message.ProcessedOnUtc == null &&
                    message.DeadLetteredOnUtc == null &&
                    message.AvailableOnUtc <= now &&
                    (message.LockedUntilUtc == null || message.LockedUntilUtc <= now))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(message => message.LockId, lockId)
                    .SetProperty(message => message.LockedUntilUtc, now.AddSeconds(_options.LeaseDurationSeconds)),
                    cancellationToken);
        }

        var claimedMessages = await dbContext.OutboxMessages
            .AsNoTracking()
            .Where(message => message.LockId == lockId && message.ProcessedOnUtc == null)
            .OrderBy(message => message.OccurredOnUtc)
            .ToListAsync(cancellationToken);

        var processedCount = 0;
        foreach (var message in claimedMessages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (!eventTypeRegistry.TryGetEventType(message.EventType, out var eventType))
                    throw new InvalidOperationException($"Outbox event type '{message.EventType}' is not allow-listed.");

                var domainEvent = JsonSerializer.Deserialize(message.Payload, eventType)
                    ?? throw new InvalidOperationException($"Outbox payload for '{message.EventType}' deserialized to null.");

                if (domainEvent is not Shopera.Domain.Common.IDomainEvent typedEvent)
                    throw new InvalidOperationException($"Outbox payload '{message.EventType}' is not a domain event.");

                await dispatcher.DispatchAsync(typedEvent, cancellationToken);

                var completedAt = DateTime.UtcNow;
                var updated = await dbContext.OutboxMessages
                    .Where(item => item.Id == message.Id && item.LockId == lockId && item.ProcessedOnUtc == null)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.ProcessedOnUtc, completedAt)
                        .SetProperty(item => item.LockId, (Guid?)null)
                        .SetProperty(item => item.LockedUntilUtc, (DateTime?)null)
                        .SetProperty(item => item.LastError, (string?)null),
                        cancellationToken);

                if (updated == 1)
                    processedCount++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                await RecordFailureAsync(message.Id, lockId, message.RetryCount, exception, cancellationToken);
            }
        }

        return processedCount;
    }

    private async Task RecordFailureAsync(
        Guid messageId,
        Guid lockId,
        int currentRetryCount,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var nextRetryCount = checked(currentRetryCount + 1);
        var deadLetter = nextRetryCount >= _options.MaxRetryCount;
        var delaySeconds = CalculateRetryDelay(nextRetryCount);
        var nextAttempt = DateTime.UtcNow.AddSeconds(delaySeconds);
        var error = exception.ToString();
        if (error.Length > 4000)
            error = error[..4000];

        await dbContext.OutboxMessages
            .Where(message => message.Id == messageId && message.LockId == lockId && message.ProcessedOnUtc == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(message => message.RetryCount, nextRetryCount)
                .SetProperty(message => message.LastError, error)
                .SetProperty(message => message.AvailableOnUtc, nextAttempt)
                .SetProperty(message => message.DeadLetteredOnUtc,
                    deadLetter ? DateTime.UtcNow : (DateTime?)null)
                .SetProperty(message => message.LockId, (Guid?)null)
                .SetProperty(message => message.LockedUntilUtc, (DateTime?)null),
                cancellationToken);

        logger.LogError(
            exception,
            "Outbox message {OutboxMessageId} failed on attempt {RetryCount}. Dead-lettered: {DeadLettered}.",
            messageId,
            nextRetryCount,
            deadLetter);
    }

    private int CalculateRetryDelay(int retryCount)
    {
        var exponent = Math.Min(retryCount - 1, 20);
        var delay = _options.BaseRetryDelaySeconds * Math.Pow(2, exponent);
        return (int)Math.Min(delay, _options.MaxRetryDelaySeconds);
    }

    private void ValidateOptions()
    {
        if (_options.BatchSize is < 1 or > 500)
            throw new InvalidOperationException("Outbox:BatchSize must be between 1 and 500.");
        if (_options.PollingIntervalSeconds < 1)
            throw new InvalidOperationException("Outbox:PollingIntervalSeconds must be positive.");
        if (_options.MaxRetryCount < 1)
            throw new InvalidOperationException("Outbox:MaxRetryCount must be positive.");
        if (_options.LeaseDurationSeconds < 10)
            throw new InvalidOperationException("Outbox:LeaseDurationSeconds must be at least 10.");
        if (_options.BaseRetryDelaySeconds < 1 || _options.MaxRetryDelaySeconds < _options.BaseRetryDelaySeconds)
            throw new InvalidOperationException("Outbox retry delays are invalid.");
    }
}
