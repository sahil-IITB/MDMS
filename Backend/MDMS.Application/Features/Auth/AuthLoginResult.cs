namespace MDMS.Application.Features.Auth;

public enum AuthLoginStatus
{
    Success,
    InvalidCredentials,
    LockedOut,
    Inactive
}

public sealed record AuthLoginResult(
    AuthLoginStatus Status,
    AuthUserDto? User = null);
