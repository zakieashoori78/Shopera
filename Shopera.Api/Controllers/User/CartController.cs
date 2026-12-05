using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Shopera.Application.DTOs.Cart;
using Shopera.Application.Features.Shopping.Cart;
using Microsoft.AspNetCore.RateLimiting;

namespace Shopera.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [EnableRateLimiting("AuthenticatedWrite")]
    public class CartController : ControllerBase
    {
        private readonly ICartService _cartService;

        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddToCart(
            AddToCartDto dto, CancellationToken cancellationToken)
        {
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            var result = await _cartService.AddToCartAsync(
                userId,
                dto, cancellationToken);

            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetCart(CancellationToken cancellationToken)
        {
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            var result = await _cartService.GetCartAsync(userId, cancellationToken);

            if (result == null)
                return NotFound("Cart not found.");

            return Ok(result);
        }

        [HttpPut("update")]
        public async Task<IActionResult> UpdateCartItem(
            UpdateCartItemDto dto, CancellationToken cancellationToken)
        {
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            var result =
                await _cartService.UpdateCartItemAsync(
                    userId,
                    dto, cancellationToken);

            if (!result)
                return NotFound();

            return NoContent();
        }

        [HttpDelete("remove/{cartItemId}")]
        public async Task<IActionResult> RemoveCartItem(
            int cartItemId, CancellationToken cancellationToken)
        {
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            var result =
                await _cartService.RemoveCartItemAsync(
                    userId,
                    cartItemId, cancellationToken);

            if (!result)
                return NotFound(
                    "Cart item not found.");

            return NoContent();
        }

        [HttpDelete("clear")]
        public async Task<IActionResult> ClearCart(CancellationToken cancellationToken)
        {
            var userId = GetUserId();
            if (userId is null) return Unauthorized();

            var result =
                await _cartService.ClearCartAsync(userId, cancellationToken);

            if (!result)
                return NotFound("Cart not found.");

            return NoContent();
        }

        private string? GetUserId() =>
            User.FindFirstValue(ClaimTypes.NameIdentifier);
    }
}