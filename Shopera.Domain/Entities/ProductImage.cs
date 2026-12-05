using Shopera.Domain.Common;

namespace Shopera.Domain.Entities;

/// <summary>Product-owned image reference. Binary storage is handled by Infrastructure.</summary>
public sealed class ProductImage : Entity<int>
{
    private ProductImage() { } // EF Core

    public string ImageUrl { get; private set; } = string.Empty;
    public int ProductId { get; private set; }
    public Product Product { get; private set; } = null!;

    internal static ProductImage Create(Product product, string imageUrl)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (string.IsNullOrWhiteSpace(imageUrl) || imageUrl.Trim().Length > 2048)
            throw new DomainException("Image URL is required and cannot exceed 2048 characters.");

        return new ProductImage
        {
            Product = product,
            ProductId = product.Id,
            ImageUrl = imageUrl.Trim()
        };
    }
}
