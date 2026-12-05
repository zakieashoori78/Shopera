using Shopera.Domain.Common;
using Shopera.Domain.Enums;

namespace Shopera.Domain.Events;

public sealed record InvoiceStatusChangedDomainEvent(
    int InvoiceId,
    InvoiceStatus PreviousStatus,
    InvoiceStatus CurrentStatus,
    DateTime OccurredOnUtc) : IDomainEvent;
