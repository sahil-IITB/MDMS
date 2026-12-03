using MDMS.Application.Features.Users;
using MDMS.Application.Features.Zones;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Users;

public sealed class UserQueryService(ApplicationDbContext db) : IUserQueryService
{
    public async Task<PagedResultDto<EnterpriseUserDto>> GetUsersAsync(
        EnterpriseUserListQuery query,
        CancellationToken cancellationToken = default)
    {
        ValidateQuery(query);

        var users =
            from user in db.Users.AsNoTracking()
            join userRole in db.UserRoles.AsNoTracking()
                on user.Id equals userRole.UserId
            join role in db.Roles.AsNoTracking()
                on userRole.RoleId equals role.Id
            select new { User = user, RoleName = role.Name ?? string.Empty };

        if (query.ZoneId.HasValue)
        {
            users = users.Where(row => row.RoleName == "End-user"
                ? db.CustomerAccounts.Any(account =>
                    account.ApplicationUserId == row.User.Id &&
                    account.ZoneId == query.ZoneId.Value)
                : row.User.ZoneId == query.ZoneId.Value);
        }

        users = query.Category switch
        {
            EnterpriseUserCategory.All => users.Where(row =>
                row.RoleName == "Enterprise Admin" ||
                row.RoleName == "Zone Admin" ||
                row.RoleName == "End-user"),
            EnterpriseUserCategory.Admins => users.Where(row =>
                row.RoleName == "Enterprise Admin" || row.RoleName == "Zone Admin"),
            EnterpriseUserCategory.ZoneAdmins =>
                users.Where(row => row.RoleName == "Zone Admin"),
            EnterpriseUserCategory.Consumers =>
                users.Where(row => row.RoleName == "End-user"),
            _ => throw new ArgumentOutOfRangeException(nameof(query.Category))
        };

        if (query.IsActive.HasValue)
        {
            users = users.Where(row => row.User.IsActive == query.IsActive.Value);
        }

        var search = query.Search?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(search))
        {
            var userCodeSearch = search.StartsWith("usr-", StringComparison.Ordinal)
                ? search[4..]
                : search;
            users = users.Where(row =>
                row.User.DisplayName.ToLower().Contains(search) ||
                (row.User.Email ?? string.Empty).ToLower().Contains(search) ||
                row.User.Id.ToString().ToLower().Contains(userCodeSearch));
        }

        var total = await users.CountAsync(cancellationToken);
        var orderedUsers = (query.SortBy, query.SortDescending) switch
        {
            (EnterpriseUserSortField.Name, false) =>
                users.OrderBy(row => row.User.DisplayName),
            (EnterpriseUserSortField.Name, true) =>
                users.OrderByDescending(row => row.User.DisplayName),
            (EnterpriseUserSortField.Email, false) =>
                users.OrderBy(row => row.User.Email),
            (EnterpriseUserSortField.Email, true) =>
                users.OrderByDescending(row => row.User.Email),
            (EnterpriseUserSortField.Role, false) =>
                users.OrderBy(row => row.RoleName),
            (EnterpriseUserSortField.Role, true) =>
                users.OrderByDescending(row => row.RoleName),
            (EnterpriseUserSortField.ZoneName, false) =>
                users.OrderBy(row => db.Zones
                    .Where(zone => zone.Id == (row.RoleName == "End-user"
                        ? db.CustomerAccounts
                            .Where(account => account.ApplicationUserId == row.User.Id)
                            .Select(account => account.ZoneId)
                            .FirstOrDefault()
                        : row.User.ZoneId))
                    .Select(zone => zone.Name)
                    .FirstOrDefault()),
            (EnterpriseUserSortField.ZoneName, true) =>
                users.OrderByDescending(row => db.Zones
                    .Where(zone => zone.Id == (row.RoleName == "End-user"
                        ? db.CustomerAccounts
                            .Where(account => account.ApplicationUserId == row.User.Id)
                            .Select(account => account.ZoneId)
                            .FirstOrDefault()
                        : row.User.ZoneId))
                    .Select(zone => zone.Name)
                    .FirstOrDefault()),
            (EnterpriseUserSortField.Status, false) =>
                users.OrderBy(row => row.User.IsActive),
            (EnterpriseUserSortField.Status, true) =>
                users.OrderByDescending(row => row.User.IsActive),
            (EnterpriseUserSortField.CreatedOn, false) =>
                users.OrderBy(row => row.User.CreatedAt),
            (EnterpriseUserSortField.CreatedOn, true) =>
                users.OrderByDescending(row => row.User.CreatedAt),
            (EnterpriseUserSortField.UserCode, false) =>
                users.OrderBy(row => row.User.Id),
            (EnterpriseUserSortField.UserCode, true) =>
                users.OrderByDescending(row => row.User.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(query.SortBy))
        };
        var rows = await orderedUsers
            .ThenBy(row => row.User.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(row => new UserRow(
                row.User.Id,
                row.User.DisplayName,
                row.User.Email ?? string.Empty,
                row.User.PhoneNumber ?? string.Empty,
                row.RoleName,
                row.RoleName == "End-user"
                    ? db.CustomerAccounts
                        .Where(account => account.ApplicationUserId == row.User.Id)
                        .Select(account => account.ZoneId)
                        .FirstOrDefault()
                    : row.User.ZoneId,
                db.Zones.Where(zone => zone.Id == (row.RoleName == "End-user"
                        ? db.CustomerAccounts
                            .Where(account => account.ApplicationUserId == row.User.Id)
                            .Select(account => account.ZoneId)
                            .FirstOrDefault()
                        : row.User.ZoneId))
                    .Select(zone => zone.Name)
                    .FirstOrDefault(),
                row.User.IsActive,
                row.User.CreatedAt))
            .ToListAsync(cancellationToken);

        var items = rows.Select(row => new EnterpriseUserDto(
            row.Id,
            $"USR-{row.Id.ToString("N")[..8].ToUpperInvariant()}",
            row.Name,
            row.Email,
            row.Phone,
            row.RoleName == "End-user" ? "Consumer" : row.RoleName,
            row.ZoneId,
            row.ZoneName,
            row.IsActive ? "Active" : "Deactivated",
            row.CreatedAt))
            .ToArray();

        return new PagedResultDto<EnterpriseUserDto>(items, total);
    }

    private static void ValidateQuery(EnterpriseUserListQuery query)
    {
        if (query.Page is < 1 or > 100000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.Page),
                "Page must be between 1 and 100000.");
        }

        if (query.PageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.PageSize),
                "Page size must be between 1 and 100.");
        }

        if (query.Search?.Length > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(query.Search),
                "Search text cannot exceed 100 characters.");
        }

        if (!Enum.IsDefined(query.SortBy))
        {
            throw new ArgumentOutOfRangeException(nameof(query.SortBy));
        }

        if (!Enum.IsDefined(query.Category))
        {
            throw new ArgumentOutOfRangeException(nameof(query.Category));
        }
    }

    private sealed record UserRow(
        Guid Id,
        string Name,
        string Email,
        string Phone,
        string RoleName,
        Guid? ZoneId,
        string? ZoneName,
        bool IsActive,
        DateTimeOffset? CreatedAt);
}
