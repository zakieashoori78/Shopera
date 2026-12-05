using Shopera.Domain.Common;

namespace Shopera.Domain.Entities;

/// <summary>Category aggregate root.</summary>
public sealed class Category : AggregateRoot<int>
{
    private readonly List<Product> _products = [];

    private Category() { } // EF Core

    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public DateTime CreateDate { get; private set; }
    public IReadOnlyCollection<Product> Products => _products.AsReadOnly();

    public static Category Create(string name, string slug)
    {
        var category = new Category { CreateDate = DateTime.UtcNow };
        category.Rename(name, slug);
        return category;
    }

    public void Rename(string name, string slug)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
            throw new DomainException("Category name is required and cannot exceed 150 characters.");
        if (string.IsNullOrWhiteSpace(slug) || slug.Trim().Length > 180)
            throw new DomainException("Category slug is required and cannot exceed 180 characters.");

        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
    }
}
