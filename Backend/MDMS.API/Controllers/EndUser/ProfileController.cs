using System.ComponentModel.DataAnnotations;
using MDMS.Application.Features.Customers;
using MDMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers.EndUser;

[ApiController]
[Authorize]
[Route("api/end-user/profile")]
public sealed class ProfileController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<EndUserProfile>> GetProfile()
    {
        if (!Guid.TryParse(userManager.GetUserId(User), out var userId))
        {
            return Unauthorized();
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null || user.Id != userId || !user.IsActive)
        {
            return Unauthorized();
        }

        var profile = ToProfile(user);
        return Ok(profile);
    }

    [HttpPut]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<EndUserProfile>> UpdateProfile(UpdateEndUserProfileRequest request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        user.DisplayName = request.Name.Trim();
        var phone = request.Phone.Trim();
        if (user.PhoneNumber != phone)
        {
            user.PhoneNumber = phone;
            user.PhoneNumberConfirmed = false;
        }

        return await SaveProfileAsync(user);
    }

    [HttpPut("notification-preferences")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<EndUserProfile>> UpdateNotificationPreferences(
        UpdateNotificationPreferencesRequest request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        user.EmailNotificationsEnabled = request.Email!.Value;
        user.SmsNotificationsEnabled = request.Sms!.Value;

        return await SaveProfileAsync(user);
    }

    [HttpPut("password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        await signInManager.RefreshSignInAsync(user);
        return NoContent();
    }

    public sealed record ChangePasswordRequest(
        [Required] string CurrentPassword,
        [Required, StringLength(1024, MinimumLength = 8)] string NewPassword);

    private async Task<ActionResult<EndUserProfile>> SaveProfileAsync(ApplicationUser user)
    {
        var result = await userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            return ToProfile(user);
        }

        if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
        {
            return Conflict(new ProblemDetails
            {
                Title = "Profile changed",
                Detail = "Reload your profile and try again."
            });
        }

        ModelState.AddModelError("profile", string.Join(" ", result.Errors.Select(error => error.Description)));
        return ValidationProblem(ModelState);
    }

    private static EndUserProfile ToProfile(ApplicationUser user) => new(
        user.Id,
        user.DisplayName,
        user.Email ?? string.Empty,
        user.PhoneNumber ?? string.Empty,
        new NotificationPreferences(user.EmailNotificationsEnabled, user.SmsNotificationsEnabled));
}
