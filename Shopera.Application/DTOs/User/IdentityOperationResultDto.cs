namespace Shopera.Application.DTOs.User;

public sealed class IdentityOperationResultDto
{
    public bool Succeeded { get; init; }
    public IReadOnlyCollection<string> Errors { get; init; } = Array.Empty<string>();

    public static IdentityOperationResultDto Success() => new() { Succeeded = true };
    public static IdentityOperationResultDto Failure(IEnumerable<string> errors) =>
        new() { Succeeded = false, Errors = errors.ToArray() };
}
