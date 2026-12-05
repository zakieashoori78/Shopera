using Shopera.Domain.Common;

namespace Shopera.Domain.Entities;

/// <summary>Product-owned specification entry.</summary>
public sealed class ProductDetail : Entity<int>
{
    private ProductDetail() { } // EF Core

    public int ProductId { get; private set; }
    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;
    public Product Product { get; private set; } = null!;

    internal static ProductDetail Create(Product product, string key, string value)
    {
        ArgumentNullException.ThrowIfNull(product);
        var detail = new ProductDetail { Product = product, ProductId = product.Id };
        detail.Update(key, value);
        return detail;
    }

    internal void Update(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Trim().Length > 100)
            throw new DomainException("Product detail key is required and cannot exceed 100 characters.");
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > 1000)
            throw new DomainException("Product detail value is required and cannot exceed 1000 characters.");
        Key = key.Trim();
        Value = value.Trim();
    }
}
