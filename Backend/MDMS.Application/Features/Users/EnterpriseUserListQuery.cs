namespace MDMS.Application.Features.Users;

public sealed record EnterpriseUserListQuery(
    Guid? ZoneId,
    int Page,
    int PageSize,
    string? Search,
    bool? IsActive,
    EnterpriseUserCategory Category,
    EnterpriseUserSortField SortBy,
    bool SortDescending);
