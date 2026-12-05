namespace Shopera.Domain.Common;

/// <summary>Marker contract for immutable facts raised by the domain.</summary>
public interface IDomainEvent
{
    DateTime OccurredOnUtc { get; }
}
