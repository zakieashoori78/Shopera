using Shopera.Domain.Common;

namespace Shopera.Domain.Events;

public sealed record ProductStockChangedDomainEvent(
    int ProductId,
    int PreviousStock,
    int CurrentStock,
    DateTime OccurredOnUtc) : IDomainEvent;
