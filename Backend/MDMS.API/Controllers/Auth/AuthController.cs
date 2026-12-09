using MDMS.Application.Features.Auth;
using MDMS.Application.Features.Settings;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.Auth;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAuthService authService,
    IAntiforgery antiforgery) : ControllerBase
{
    private const string PasswordResetResponseMessage =
        "If an account exists for that email, password reset instructions will be sent.";

    [Authorize]
    [HttpGet("session-policy")]
    public async Task<IActionResult> GetSessionPolicy(
        [FromServices] IEnterpriseSettingsService settings, CancellationToken cancellationToken)
    {
        var policy = await settings.GetAsync(cancellationToken);
        return Ok(new { autoLogoutMinutes = policy?.Policies.AutoLogoutMinutes ?? 30 });
    }

    [AllowAnonymous]
    [HttpGet("csrf")]
    public IActionResult GetCsrfToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { requestToken = tokens.RequestToken });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        [FromBody] AuthLoginRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return ValidationProblem(new ValidationProblemDetails
            {
                Errors = new Dictionary<string, string[]>
                {
                    ["credentials"] = ["Email and password are required."]
                }
            });
        }

        var result = await authService.LoginAsync(request, cancellationToken);
        if (result.Status != AuthLoginStatus.Success || result.User is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Sign-in failed",
                Detail = result.Status switch
                {
                    AuthLoginStatus.UnknownEmail => "No account matches this email address.",
                    AuthLoginStatus.ZoneSuspended => "Your zone has been suspended. Contact your administrator to restore sign-in access.",
                    AuthLoginStatus.Inactive => "This account has been deactivated. Contact your administrator.",
                    AuthLoginStatus.LockedOut => "Too many sign-in attempts. Wait and try again.",
                    _ => "The password is incorrect."
                }
            });
        }

        return Ok(result.User);
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] AuthForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await authService.RequestPasswordResetAsync(request.Email, cancellationToken);
        return Ok(new { message = PasswordResetResponseMessage });
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
        [FromBody] AuthResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.ResetPasswordAsync(request, cancellationToken);
        if (result.Status == AuthPasswordResetStatus.Success)
        {
            return Ok(new { message = "Your password has been reset. You can now sign in." });
        }

        if (result.Status == AuthPasswordResetStatus.AccountNotFound)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "No account exists",
                Detail = "No account exists for the provided email address."
            });
        }

        if (result.Status == AuthPasswordResetStatus.InvalidToken)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid or expired password reset link",
                Detail = "Request a new password reset link and try again."
            });
        }

        return ValidationProblem(new ValidationProblemDetails
        {
            Errors = new Dictionary<string, string[]>
            {
                ["newPassword"] = result.Errors?.ToArray() ?? Array.Empty<string>()
            }
        });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var user = await authService.GetCurrentUserAsync(User, cancellationToken);
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(user);
    }

    [Authorize]
    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await authService.LogoutAsync(cancellationToken);
        return NoContent();
    }
}
