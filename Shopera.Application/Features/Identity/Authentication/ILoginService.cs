using Shopera.Application.DTOs.User;

namespace Shopera.Application.Features.Identity.Authentication;

public interface ILoginService
{
    Task<LoginResponseDto?> LoginAsync(LoginDto model, CancellationToken cancellationToken = default);
}
