using Shopera.Domain.Common;
using Shopera.Domain.Events;

namespace Shopera.Infrastructure.Persistence.Outbox;

/// <summary>
/// Explicit allow-list for event payload deserialization. Never resolves arbitrary
/// CLR type names from database content.
/// </summary>
public sealed class DomainEventTypeRegistry
{
    private static readonly IReadOnlyDictionary<string, Type> EventTypes =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            [typeof(OrderStatusChangedDomainEvent).FullName!] = typeof(OrderStatusChangedDomainEvent),
            [typeof(InvoiceStatusChangedDomainEvent).FullName!] = typeof(InvoiceStatusChangedDomainEvent),
            [typeof(ProductStockChangedDomainEvent).FullName!] = typeof(ProductStockChangedDomainEvent)
        };

    public bool TryGetEventType(string eventTypeName, out Type eventType) =>
        EventTypes.TryGetValue(eventTypeName, out eventType!);
}
