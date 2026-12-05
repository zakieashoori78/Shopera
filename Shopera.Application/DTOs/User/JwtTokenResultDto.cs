namespace Shopera.Application.DTOs.User;

public sealed class JwtTokenResultDto
{
    public string Token { get; init; } = string.Empty;
    public DateTime ExpiresAtUtc { get; init; }
}
