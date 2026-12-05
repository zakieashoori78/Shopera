using Microsoft.Extensions.Logging;
using Shopera.Application.Interfaces.Events;
using Shopera.Domain.Events;

namespace Shopera.Infrastructure.Persistence.Outbox.Handlers;

public sealed class ProductStockChangedLoggingHandler(ILogger<ProductStockChangedLoggingHandler> logger)
    : IDomainEventHandler<ProductStockChangedDomainEvent>
{
    public Task HandleAsync(ProductStockChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Product {ProductId} stock changed from {PreviousStock} to {CurrentStock} at {OccurredOnUtc}.",
            domainEvent.ProductId,
            domainEvent.PreviousStock,
            domainEvent.CurrentStock,
            domainEvent.OccurredOnUtc);
        return Task.CompletedTask;
    }
}
