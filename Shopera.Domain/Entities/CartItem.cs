using Shopera.Domain.Common;

namespace Shopera.Domain.Entities;

/// <summary>Child entity of the Cart aggregate.</summary>
public sealed class CartItem : Entity<int>
{
    private CartItem() { } // EF Core

    public int CartId { get; private set; }
    public int ProductId { get; private set; }
    public int Quantity { get; private set; }
    public Cart Cart { get; private set; } = null!;
    public Product Product { get; private set; } = null!;

    internal static CartItem Create(Cart cart, int productId, int quantity)
    {
        ArgumentNullException.ThrowIfNull(cart);
        if (productId <= 0) throw new DomainException("Product identifier must be positive.");
        if (quantity <= 0) throw new DomainException("Quantity must be greater than zero.");

        return new CartItem
        {
            Cart = cart,
            CartId = cart.Id,
            ProductId = productId,
            Quantity = quantity
        };
    }

    internal void ChangeQuantity(int quantity)
    {
        if (quantity <= 0) throw new DomainException("Quantity must be greater than zero.");
        Quantity = quantity;
    }
}
