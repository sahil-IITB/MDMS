using System.Security.Claims;

namespace MDMS.Application.Features.Auth;

public interface IAuthService
{
    Task<AuthLoginResult> LoginAsync(
        AuthLoginRequest request,
        CancellationToken cancellationToken = default);

    Task RequestPasswordResetAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<AuthPasswordResetResult> ResetPasswordAsync(
        AuthResetPasswordRequest request,
        CancellationToken cancellationToken = default);

    Task LogoutAsync(CancellationToken cancellationToken = default);

    Task<AuthUserDto?> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default);
}
