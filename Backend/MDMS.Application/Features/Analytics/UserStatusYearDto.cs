namespace MDMS.Application.Features.Analytics;

public sealed record UserStatusYearDto(
    int Id,
    int Year,
    int Active,
    int Deactivated);
