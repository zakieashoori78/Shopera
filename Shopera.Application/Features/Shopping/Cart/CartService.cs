using Shopera.Application.DTOs.Cart;
using Shopera.Application.Interfaces.Persistence;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Domain.Common;

namespace Shopera.Application.Features.Shopping.Cart;

public sealed class CartService(
    ICartRepository carts,
    IProductRepository products,
    IUnitOfWork unitOfWork) : ICartService
{
    public async Task<CartDto> AddToCartAsync(string userId, AddToCartDto dto, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(dto.ProductId, cancellationToken)
            ?? throw new DomainException("Product was not found.");
        var cart = await carts.GetByUserIdAsync(userId, cancellationToken);
        if (cart is null)
        {
            cart = Shopera.Domain.Entities.Cart.CreateForUser(userId);
            await carts.AddAsync(cart, cancellationToken);
        }
        cart.AddProduct(product.Id, dto.Quantity, product.Stock);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetCartAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("Cart could not be reloaded after update.");
    }

    public async Task<CartDto?> GetCartAsync(string userId, CancellationToken cancellationToken = default)
    {
        var cart = await carts.GetByUserIdAsync(userId, cancellationToken);
        if (cart is null) return null;
        var items = cart.CartItems.Select(x => new CartItemDto
        {
            CartItemId = x.Id, ProductId = x.ProductId, ProductName = x.Product.Title,
            Quantity = x.Quantity, UnitPrice = x.Product.Price, TotalPrice = x.Product.Price * x.Quantity
        }).ToList();
        return new CartDto { CartId = cart.Id, Items = items, TotalPrice = items.Sum(x => x.TotalPrice) };
    }

    public async Task<bool> UpdateCartItemAsync(string userId, UpdateCartItemDto dto, CancellationToken cancellationToken = default)
    {
        var cart = await carts.GetByUserIdAsync(userId, cancellationToken);
        if (cart is null) return false;
        var item = cart.CartItems.FirstOrDefault(x => x.Id == dto.CartItemId);
        if (item is null) return false;
        var product = await products.GetByIdAsync(item.ProductId, cancellationToken);
        if (product is null) return false;
        cart.ChangeItemQuantity(item.Id, dto.Quantity, product.Stock);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RemoveCartItemAsync(string userId, int cartItemId, CancellationToken cancellationToken = default)
    {
        var cart = await carts.GetByUserIdAsync(userId, cancellationToken);
        if (cart is null || !cart.CartItems.Any(x => x.Id == cartItemId)) return false;
        cart.RemoveItem(cartItemId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ClearCartAsync(string userId, CancellationToken cancellationToken = default)
    {
        var cart = await carts.GetByUserIdAsync(userId, cancellationToken);
        if (cart is null) return false;
        cart.Clear();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
