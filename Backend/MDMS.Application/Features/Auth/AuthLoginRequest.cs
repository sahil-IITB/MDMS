namespace MDMS.Application.Features.Auth;

public sealed class AuthLoginRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public bool RememberMe { get; init; }
}
