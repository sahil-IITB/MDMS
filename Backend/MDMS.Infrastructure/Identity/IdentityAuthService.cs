using MDMS.Application.Features.Auth;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;

namespace MDMS.Infrastructure.Identity;

public sealed class IdentityAuthService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IPasswordResetEmailSender passwordResetEmailSender,
    IConfiguration configuration,
    ILogger<IdentityAuthService> logger) : IAuthService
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

        if (user is null)
        {
            return new AuthLoginResult(AuthLoginStatus.UnknownEmail);
        }

        if (!user.IsActive)
        {
            return new AuthLoginResult(AuthLoginStatus.Inactive);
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

        var roles = await userManager.GetRolesAsync(user);
        if (roles.Contains("End-user") && await (
            from account in db.CustomerAccounts
            join zone in db.Zones on account.ZoneId equals (Guid?)zone.Id
            where account.ApplicationUserId == user.Id && zone.Status == ZoneStatus.Deactivated
            select account.Id).AnyAsync(cancellationToken))
        {
            return new AuthLoginResult(AuthLoginStatus.ZoneSuspended);
        }

        await signInManager.SignInAsync(user, isPersistent: request.RememberMe);
        var userDto = new AuthUserDto(
            user.Id,
            user.Email ?? normalizedEmail,
            user.DisplayName,
            roles.ToArray());

        return new AuthLoginResult(AuthLoginStatus.Success, userDto);
    }

    public async Task RequestPasswordResetAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedEmail = email.Trim();
        var user = await userManager.FindByEmailAsync(normalizedEmail);
        if (user is null || !user.IsActive || string.IsNullOrWhiteSpace(user.Email))
        {
            return;
        }

        var resetPageUrl = configuration["Auth:PasswordReset:ResetPageUrl"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(resetPageUrl))
        {
            logger.LogError(
                "Password reset email was not sent because Auth:PasswordReset:ResetPageUrl is not configured.");
            return;
        }

        var identityToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(identityToken));
        var resetLink = $"{resetPageUrl}/{Uri.EscapeDataString(encodedToken)}?email={Uri.EscapeDataString(user.Email)}";

        try
        {
            await passwordResetEmailSender.SendPasswordResetLinkAsync(
                user.Email,
                resetLink,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            // Do not reveal whether the account exists or whether delivery failed.
            logger.LogError(exception, "Failed to send a password reset email.");
        }
    }

    public async Task<AuthPasswordResetResult> ResetPasswordAsync(
        AuthResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return new AuthPasswordResetResult(AuthPasswordResetStatus.AccountNotFound);
        }

        if (!user.IsActive)
        {
            return new AuthPasswordResetResult(AuthPasswordResetStatus.InvalidToken);
        }

        string identityToken;
        try
        {
            identityToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
        }
        catch (FormatException)
        {
            return new AuthPasswordResetResult(AuthPasswordResetStatus.InvalidToken);
        }

        var result = await userManager.ResetPasswordAsync(user, identityToken, request.NewPassword);
        if (result.Succeeded)
        {
            return new AuthPasswordResetResult(AuthPasswordResetStatus.Success);
        }

        if (result.Errors.Any(error => error.Code == "InvalidToken"))
        {
            return new AuthPasswordResetResult(AuthPasswordResetStatus.InvalidToken);
        }

        return new AuthPasswordResetResult(
            AuthPasswordResetStatus.PasswordRejected,
            result.Errors.Select(error => error.Description).ToArray());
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
