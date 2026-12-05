using Shopera.Domain.Common;

namespace Shopera.Domain.ValueObjects;

public sealed class ProductTitle : ValueObject
{
    public string Value { get; }

    public ProductTitle(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Product title is required.");

        var normalized = value.Trim();
        if (normalized.Length > 200)
            throw new DomainException("Product title cannot exceed 200 characters.");

        Value = normalized;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
