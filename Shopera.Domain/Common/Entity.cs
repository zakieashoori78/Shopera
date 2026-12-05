using System.ComponentModel.DataAnnotations.Schema;

namespace Shopera.Domain.Common;

/// <summary>Base type for entities with identity and domain-event collection.</summary>
public abstract class Entity<TId> where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public TId Id { get; protected set; } = default!;

    [NotMapped]
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();

    /// <summary>
    /// Removes only the events that have been durably persisted. This allows
    /// transaction-aware persistence to retain events until commit.
    /// </summary>
    public void RemoveDomainEvents(IEnumerable<IDomainEvent> domainEvents)
    {
        ArgumentNullException.ThrowIfNull(domainEvents);
        var captured = new HashSet<IDomainEvent>(domainEvents, ReferenceEqualityComparer.Instance);
        _domainEvents.RemoveAll(domainEvent => captured.Contains(domainEvent));
    }
}
