using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shopera.Application.DTOs.User;
using Shopera.Application.Features.Identity.Authentication;

namespace Shopera.Api.Controllers.User
{
    [ApiController]
    [AllowAnonymous]
    public class RegisterController : UserBaseController
    {
        private readonly IRegisterService _registerService;

        public RegisterController(IRegisterService registerService)
        {
            _registerService = registerService;
        }

        [HttpPost("register")]
        [EnableRateLimiting("Authentication")]
        public async Task<IActionResult> Register(RegisterDto model, CancellationToken cancellationToken)
        {
            var result = await _registerService.RegisterAsync(model, cancellationToken);

            if (!result.Succeeded)
            {
                var problem = new ValidationProblemDetails(new Dictionary<string, string[]>
                {
                    ["Identity"] = result.Errors.ToArray()
                })
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Registration failed.",
                    Instance = HttpContext.Request.Path
                };
                problem.Extensions["traceId"] = HttpContext.TraceIdentifier;
                return BadRequest(problem);
            }

            return Ok(new { message = "Registration successful" });
        }
    }
}