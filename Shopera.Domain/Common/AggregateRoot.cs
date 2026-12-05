namespace Shopera.Domain.Common;

/// <summary>
/// Aggregate root is the consistency boundary through which an aggregate is changed.
/// </summary>
public abstract class AggregateRoot<TId> : Entity<TId> where TId : notnull
{
}
