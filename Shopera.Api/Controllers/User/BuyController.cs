using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shopera.Application.Features.Checkout;
using System.Security.Claims;

namespace Shopera.API.Controllers.User
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "User")]
    public class BuyController : ControllerBase
    {
        private readonly ICheckoutService _checkoutService;

        public BuyController(ICheckoutService checkoutService)
        {
            _checkoutService = checkoutService;
        }

        [HttpPost("checkout")]
        [EnableRateLimiting("Checkout")]
        public async Task<IActionResult> Checkout([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken cancellationToken)
        {
            var userId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "A valid Idempotency-Key header is required.",
                    detail: "Provide a unique key of 1 to 128 characters for this checkout attempt.");

            var result = await _checkoutService.CheckoutAsync(userId, idempotencyKey, cancellationToken);
            return Ok(result);
        }
    }
}