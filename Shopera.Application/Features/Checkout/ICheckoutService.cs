using Shopera.Application.DTOs.Checkout;

namespace Shopera.Application.Features.Checkout;

public interface ICheckoutService
{
    Task<CheckoutResultDto> CheckoutAsync(string userId, string requestKey, CancellationToken cancellationToken = default);
}
