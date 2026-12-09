namespace MDMS.Application.Features.Auth;

public enum AuthLoginStatus
{
    Success,
    InvalidCredentials,
    LockedOut,
    Inactive,
    UnknownEmail,
    ZoneSuspended
}

public sealed record AuthLoginResult(
    AuthLoginStatus Status,
    AuthUserDto? User = null);
