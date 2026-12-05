namespace Shopera.Application.Common;

/// <summary>Signals an optimistic-concurrency conflict without leaking EF Core into outer layers.</summary>
public sealed class ConcurrencyException : Exception
{
    public ConcurrencyException(string message, Exception innerException)
        : base(message, innerException) { }
}
