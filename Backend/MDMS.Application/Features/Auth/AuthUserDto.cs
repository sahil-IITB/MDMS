namespace MDMS.Application.Features.Auth;

public sealed record AuthUserDto(
    Guid Id,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles);
