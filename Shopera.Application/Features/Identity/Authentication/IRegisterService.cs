using Shopera.Application.DTOs.User;

namespace Shopera.Application.Features.Identity.Authentication;

public interface IRegisterService
{
    Task<IdentityOperationResultDto> RegisterAsync(RegisterDto model, CancellationToken cancellationToken = default);
}
