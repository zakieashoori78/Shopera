using Shopera.Application.DTOs.Cart;

namespace Shopera.Application.Features.Shopping.Cart;

public interface ICartService
{
    Task<CartDto> AddToCartAsync(string userId, AddToCartDto dto, CancellationToken cancellationToken = default);
    Task<CartDto?> GetCartAsync(string userId, CancellationToken cancellationToken = default);
    Task<bool> UpdateCartItemAsync(string userId, UpdateCartItemDto dto, CancellationToken cancellationToken = default);
    Task<bool> RemoveCartItemAsync(string userId, int cartItemId, CancellationToken cancellationToken = default);
    Task<bool> ClearCartAsync(string userId, CancellationToken cancellationToken = default);
}
