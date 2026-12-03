namespace MDMS.Application.Features.Users;

public sealed record EnterpriseUserDto(
    Guid Id,
    string UserCode,
    string Name,
    string Email,
    string Phone,
    string Role,
    Guid? ZoneId,
    string? ZoneName,
    string Status,
    DateTimeOffset? CreatedOn);
