using Shopera.Application.DTOs.User;

namespace Shopera.Application.Features.Identity.Authentication;

public interface IJwtService
{
    Task<JwtTokenResultDto> GenerateTokenAsync(
        TokenUserDto user,
        CancellationToken cancellationToken = default);
}
