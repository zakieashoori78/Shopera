using Microsoft.AspNetCore.Identity;
using Shopera.Application.DTOs.User;
using Shopera.Application.Features.Identity.Authentication;

namespace Shopera.Infrastructure.Identity;

public sealed class LoginService(
    UserManager<DanisaIdentityUser> userManager,
    SignInManager<DanisaIdentityUser> signInManager,
    IJwtService jwtService) : ILoginService
{
    public async Task<LoginResponseDto?> LoginAsync(
        LoginDto model,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(model.UserName) || string.IsNullOrWhiteSpace(model.Password))
            return null;

        var user = await userManager.FindByNameAsync(model.UserName.Trim());
        if (user is null || await userManager.IsLockedOutAsync(user))
            return null;

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user,
            model.Password,
            lockoutOnFailure: true);

        if (!signInResult.Succeeded)
            return null;

        var roles = await userManager.GetRolesAsync(user);
        var tokenUser = new TokenUserDto
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            Roles = roles.ToArray()
        };

        var token = await jwtService.GenerateTokenAsync(tokenUser, cancellationToken);
        return new LoginResponseDto
        {
            Token = token.Token,
            Expiration = token.ExpiresAtUtc
        };
    }
}
