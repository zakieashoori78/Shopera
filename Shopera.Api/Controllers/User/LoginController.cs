using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shopera.Application.DTOs.User;
using Shopera.Application.Features.Identity.Authentication;

namespace Shopera.Api.Controllers.User
{
    [ApiController]
    [AllowAnonymous]
    public class LoginController : UserBaseController
    {
        private readonly ILoginService _loginService;

        public LoginController(ILoginService loginService)
        {
            _loginService = loginService;
        }

        [HttpPost("login")]
        [EnableRateLimiting("Authentication")]
        public async Task<IActionResult> Login(LoginDto dto, CancellationToken cancellationToken)
        {
            var result = await _loginService.LoginAsync(dto, cancellationToken);

            if (result == null)
                return Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Authentication failed.",
                    detail: "Username or password is incorrect.");

            return Ok(result);
        }
    }
}