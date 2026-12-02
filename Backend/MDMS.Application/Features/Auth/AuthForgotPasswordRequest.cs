using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.Features.Auth;

public sealed class AuthForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;
}
