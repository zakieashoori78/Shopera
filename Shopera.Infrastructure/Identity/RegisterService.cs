using Microsoft.AspNetCore.Identity;
using Shopera.Application.DTOs.User;
using Shopera.Application.Features.Identity.Authentication;

namespace Shopera.Infrastructure.Identity;

public sealed class RegisterService(UserManager<DanisaIdentityUser> userManager) : IRegisterService
{
    public async Task<IdentityOperationResultDto> RegisterAsync(
        RegisterDto model,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(model.FirstName) ||
            string.IsNullOrWhiteSpace(model.LastName) ||
            string.IsNullOrWhiteSpace(model.UserName) ||
            string.IsNullOrWhiteSpace(model.Email) ||
            string.IsNullOrWhiteSpace(model.Password))
        {
            return IdentityOperationResultDto.Failure(["All registration fields are required."]);
        }

        if (!string.Equals(model.Password, model.ConfirmPassword, StringComparison.Ordinal))
            return IdentityOperationResultDto.Failure(["Password and confirmation do not match."]);

        var userName = model.UserName.Trim();
        var email = model.Email.Trim();

        if (await userManager.FindByNameAsync(userName) is not null)
            return IdentityOperationResultDto.Failure(["Username already exists."]);

        if (await userManager.FindByEmailAsync(email) is not null)
            return IdentityOperationResultDto.Failure(["Email already exists."]);

        var user = new DanisaIdentityUser
        {
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            UserName = userName,
            Email = email,
            CreateDate = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
            return IdentityOperationResultDto.Failure(createResult.Errors.Select(x => x.Description));

        var roleResult = await userManager.AddToRoleAsync(user, "User");
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return IdentityOperationResultDto.Failure(roleResult.Errors.Select(x => x.Description));
        }

        return IdentityOperationResultDto.Success();
    }
}
