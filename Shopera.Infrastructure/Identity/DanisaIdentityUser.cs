using Microsoft.AspNetCore.Identity;

namespace Shopera.Infrastructure.Identity;

/// <summary>Persistence/authentication model. ASP.NET Identity is intentionally outside Domain.</summary>
public sealed class DanisaIdentityUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime CreateDate { get; set; } = DateTime.UtcNow;
}
