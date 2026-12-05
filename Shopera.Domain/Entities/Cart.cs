using Shopera.Domain.Common;

namespace Shopera.Domain.Entities;

/// <summary>Shopping cart aggregate root.</summary>
public sealed class Cart : AggregateRoot<int>
{
    private readonly List<CartItem> _cartItems = [];

    private Cart() { } // EF Core

    public string UserId { get; private set; } = string.Empty;
    public IReadOnlyCollection<CartItem> CartItems => _cartItems.AsReadOnly();

    public static Cart CreateForUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainException("A cart must belong to an authenticated user.");
        return new Cart { UserId = userId.Trim() };
    }

    public void AddProduct(int productId, int quantity, int availableStock)
    {
        if (productId <= 0) throw new DomainException("Product identifier must be positive.");
        if (quantity <= 0) throw new DomainException("Cart quantity must be greater than zero.");
        if (availableStock < 0) throw new DomainException("Available stock cannot be negative.");

        var existing = _cartItems.SingleOrDefault(x => x.ProductId == productId);
        var resultingQuantity = checked((existing?.Quantity ?? 0) + quantity);
        if (resultingQuantity > availableStock)
            throw new DomainException("Requested quantity exceeds available stock.");

        if (existing is null)
            _cartItems.Add(CartItem.Create(this, productId, quantity));
        else
            existing.ChangeQuantity(resultingQuantity);
    }

    public void ChangeItemQuantity(int cartItemId, int quantity, int availableStock)
    {
        if (quantity <= 0) throw new DomainException("Cart quantity must be greater than zero.");
        if (quantity > availableStock) throw new DomainException("Requested quantity exceeds available stock.");
        var item = _cartItems.SingleOrDefault(x => x.Id == cartItemId)
            ?? throw new DomainException("Cart item was not found.");
        item.ChangeQuantity(quantity);
    }

    public void RemoveItem(int cartItemId)
    {
        var item = _cartItems.SingleOrDefault(x => x.Id == cartItemId)
            ?? throw new DomainException("Cart item was not found.");
        _cartItems.Remove(item);
    }

    public void Clear() => _cartItems.Clear();
}
