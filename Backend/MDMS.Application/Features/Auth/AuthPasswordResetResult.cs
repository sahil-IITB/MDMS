namespace MDMS.Application.Features.Auth;

public enum AuthPasswordResetStatus
{
    Success,
    AccountNotFound,
    InvalidToken,
    PasswordRejected
}

public sealed record AuthPasswordResetResult(
    AuthPasswordResetStatus Status,
    IReadOnlyList<string>? Errors = null);
