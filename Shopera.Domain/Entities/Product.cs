using Shopera.Domain.Common;
using Shopera.Domain.Events;
using Shopera.Domain.ValueObjects;

namespace Shopera.Domain.Entities;

/// <summary>Catalog aggregate root. Stock and price changes pass through invariant-enforcing methods.</summary>
public sealed class Product : AggregateRoot<int>
{
    private readonly List<ProductDetail> _productDetails = [];
    private readonly List<ProductImage> _images = [];
    private readonly List<OrderDetail> _orderDetails = [];

    private Product() { } // EF Core

    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public DateTime CreateDate { get; private set; }
    public int? CategoryId { get; private set; }
    public Category? Category { get; private set; }
    public IReadOnlyCollection<ProductDetail> ProductDetails => _productDetails.AsReadOnly();
    public IReadOnlyCollection<OrderDetail> OrderDetails => _orderDetails.AsReadOnly();
    public IReadOnlyCollection<ProductImage> Images => _images.AsReadOnly();

    public static Product Create(string title, string description, decimal price, int stock, int? categoryId = null)
    {
        var product = new Product
        {
            Title = new ProductTitle(title).Value,
            Description = NormalizeDescription(description),
            Price = ValidatePrice(price),
            Stock = ValidateStock(stock),
            CategoryId = ValidateCategoryId(categoryId),
            CreateDate = DateTime.UtcNow
        };
        return product;
    }

    public void UpdateInformation(string title, string description, int? categoryId)
    {
        Title = new ProductTitle(title).Value;
        Description = NormalizeDescription(description);
        CategoryId = ValidateCategoryId(categoryId);
    }

    public void ChangePrice(decimal price) => Price = ValidatePrice(price);

    public void ChangeStock(int stock)
    {
        var validated = ValidateStock(stock);
        var previous = Stock;
        Stock = validated;
        if (previous != validated)
            AddDomainEvent(new ProductStockChangedDomainEvent(Id, previous, validated, DateTime.UtcNow));
    }

    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Stock decrement quantity must be greater than zero.");
        if (Stock < quantity)
            throw new DomainException($"Insufficient stock for product '{Title}'.");
        ChangeStock(Stock - quantity);
    }

    public void IncreaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Stock increment quantity must be greater than zero.");
        ChangeStock(checked(Stock + quantity));
    }

    public ProductDetail AddDetail(string key, string value)
    {
        if (_productDetails.Any(x => string.Equals(x.Key, key?.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"A product detail named '{key}' already exists.");
        var detail = ProductDetail.Create(this, key, value);
        _productDetails.Add(detail);
        return detail;
    }

    public void UpdateDetail(int detailId, string key, string value)
    {
        var detail = _productDetails.SingleOrDefault(x => x.Id == detailId)
            ?? throw new DomainException("Product detail was not found.");
        if (_productDetails.Any(x => x.Id != detailId &&
            string.Equals(x.Key, key?.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new DomainException($"A product detail named '{key}' already exists.");
        detail.Update(key, value);
    }

    public void RemoveDetail(int detailId)
    {
        var detail = _productDetails.SingleOrDefault(x => x.Id == detailId)
            ?? throw new DomainException("Product detail was not found.");
        _productDetails.Remove(detail);
    }

    public ProductImage AddImage(string imageUrl)
    {
        if (_images.Any(x => string.Equals(x.ImageUrl, imageUrl?.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new DomainException("This product image is already registered.");
        var image = ProductImage.Create(this, imageUrl);
        _images.Add(image);
        return image;
    }

    public void RemoveImage(int imageId)
    {
        var image = _images.SingleOrDefault(x => x.Id == imageId)
            ?? throw new DomainException("Product image was not found.");
        _images.Remove(image);
    }

    private static string NormalizeDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Product description is required.");
        var normalized = description.Trim();
        if (normalized.Length > 5000)
            throw new DomainException("Product description cannot exceed 5000 characters.");
        return normalized;
    }

    private static decimal ValidatePrice(decimal price)
    {
        if (price <= 0m)
            throw new DomainException("Product price must be greater than zero.");
        return decimal.Round(price, 2, MidpointRounding.ToEven);
    }

    private static int ValidateStock(int stock)
    {
        if (stock < 0)
            throw new DomainException("Product stock cannot be negative.");
        return stock;
    }

    private static int? ValidateCategoryId(int? categoryId)
    {
        if (categoryId is <= 0)
            throw new DomainException("Category identifier must be positive.");
        return categoryId;
    }
}
