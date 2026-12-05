using Microsoft.Extensions.Logging;
using Shopera.Application.Interfaces.Events;
using Shopera.Domain.Events;

namespace Shopera.Infrastructure.Persistence.Outbox.Handlers;

public sealed class OrderStatusChangedLoggingHandler(ILogger<OrderStatusChangedLoggingHandler> logger)
    : IDomainEventHandler<OrderStatusChangedDomainEvent>
{
    public Task HandleAsync(OrderStatusChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Order {OrderId} changed status from {PreviousStatus} to {CurrentStatus} at {OccurredOnUtc}.",
            domainEvent.OrderId,
            domainEvent.PreviousStatus,
            domainEvent.CurrentStatus,
            domainEvent.OccurredOnUtc);
        return Task.CompletedTask;
    }
}
