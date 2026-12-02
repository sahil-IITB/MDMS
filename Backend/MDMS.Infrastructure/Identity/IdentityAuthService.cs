using MDMS.Application.Features.Auth;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Identity;

public sealed class IdentityAuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : IAuthService
{
    public async Task<AuthLoginResult> LoginAsync(
        AuthLoginRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedEmail = request.Email.Trim();
        var normalizedEmailKey = userManager.NormalizeEmail(normalizedEmail);
        var user = await userManager.Users
            .SingleOrDefaultAsync(
                candidate => candidate.NormalizedEmail == normalizedEmailKey,
                cancellationToken);

        if (user is null || !user.IsActive)
        {
            return new AuthLoginResult(AuthLoginStatus.InvalidCredentials);
        }

        var passwordResult = await signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (passwordResult.IsLockedOut)
        {
            return new AuthLoginResult(AuthLoginStatus.LockedOut);
        }

        if (!passwordResult.Succeeded)
        {
            return new AuthLoginResult(AuthLoginStatus.InvalidCredentials);
        }

        await signInManager.SignInAsync(user, isPersistent: request.RememberMe);
        var roles = await userManager.GetRolesAsync(user);
        var userDto = new AuthUserDto(
            user.Id,
            user.Email ?? normalizedEmail,
            user.DisplayName,
            roles.ToArray());

        return new AuthLoginResult(AuthLoginStatus.Success, userDto);
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await signInManager.SignOutAsync();
    }

    public async Task<AuthUserDto?> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            return null;
        }

        var roles = await userManager.GetRolesAsync(user);
        return new AuthUserDto(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            roles.ToArray());
    }
}
