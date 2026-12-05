namespace Shopera.Application.Interfaces.Events;

/// <summary>Claims and delivers a bounded batch of committed outbox messages.</summary>
public interface IOutboxMessageProcessor
{
    Task<int> ProcessBatchAsync(CancellationToken cancellationToken = default);
}
