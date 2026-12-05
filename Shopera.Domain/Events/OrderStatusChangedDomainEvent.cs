using Shopera.Domain.Common;
using Shopera.Domain.Enums;

namespace Shopera.Domain.Events;

public sealed record OrderStatusChangedDomainEvent(
    int OrderId,
    OrderStatus PreviousStatus,
    OrderStatus CurrentStatus,
    DateTime OccurredOnUtc) : IDomainEvent;
