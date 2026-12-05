using Microsoft.Extensions.Logging;
using Shopera.Application.Interfaces.Events;
using Shopera.Domain.Events;

namespace Shopera.Infrastructure.Persistence.Outbox.Handlers;

public sealed class InvoiceStatusChangedLoggingHandler(ILogger<InvoiceStatusChangedLoggingHandler> logger)
    : IDomainEventHandler<InvoiceStatusChangedDomainEvent>
{
    public Task HandleAsync(InvoiceStatusChangedDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Invoice {InvoiceId} changed status from {PreviousStatus} to {CurrentStatus} at {OccurredOnUtc}.",
            domainEvent.InvoiceId,
            domainEvent.PreviousStatus,
            domainEvent.CurrentStatus,
            domainEvent.OccurredOnUtc);
        return Task.CompletedTask;
    }
}
