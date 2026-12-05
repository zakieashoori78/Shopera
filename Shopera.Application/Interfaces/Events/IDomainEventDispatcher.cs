using Shopera.Domain.Common;

namespace Shopera.Application.Interfaces.Events;

/// <summary>Dispatches a domain event to all registered handlers.</summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}
