using Shopera.Domain.Common;

namespace Shopera.Application.Interfaces.Events;

/// <summary>Handles one committed domain event delivered from the transactional outbox.</summary>
public interface IDomainEventHandler<in TDomainEvent> where TDomainEvent : IDomainEvent
{
    Task HandleAsync(TDomainEvent domainEvent, CancellationToken cancellationToken = default);
}
