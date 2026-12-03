using MDMS.API.Development;
using MDMS.Application.Features.Users;
using MDMS.Infrastructure.Features.Users;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Tests;

public sealed class UserCommandServiceTests
{
    [Fact]
    public async Task UpdateRole_SwitchesOnlySupportedRolesAndAuditsChanges()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var actorId = await GetEnterpriseAdminIdAsync(db);
        var user = await CreateUserAsync(userManager, "role-change", "End-user");
        var service = new UserCommandService(
            db,
            userManager,
            scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>());
        var initialAuditCount = await db.AuditLogs.CountAsync();

        Assert.Null(await service.UpdateRoleAsync(
            user.Id,
            AssignableUserRole.ZoneAdmin,
            actorId));
        Assert.Null(await service.UpdateRoleAsync(
            user.Id,
            AssignableUserRole.ZoneAdmin,
            actorId));
        Assert.Contains("Zone Admin", await userManager.GetRolesAsync(user));
        Assert.DoesNotContain("End-user", await userManager.GetRolesAsync(user));

        Assert.Null(await service.UpdateRoleAsync(
            user.Id,
            AssignableUserRole.Consumer,
            actorId));
        Assert.Contains("End-user", await userManager.GetRolesAsync(user));
        Assert.DoesNotContain("Zone Admin", await userManager.GetRolesAsync(user));
        Assert.Equal(initialAuditCount + 2, await db.AuditLogs.CountAsync());
        Assert.Equal(
            2,
            await db.AuditLogs.CountAsync(log => log.Action == "Changed user role"));
    }

    [Fact]
    public async Task UpdateRole_ProtectsEnterpriseAdminsAndUsersWithInvalidRelationships()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var actorId = await GetEnterpriseAdminIdAsync(db);
        var service = new UserCommandService(db, userManager, roleManager);
        var initialAuditCount = await db.AuditLogs.CountAsync();
        var enterpriseAdminId = actorId;
        var consumerWithMeterId = await (
                from account in db.CustomerAccounts
                join meter in db.Meters on account.Id equals meter.CustomerAccountId
                join userRole in db.UserRoles
                    on account.ApplicationUserId equals userRole.UserId
                join role in db.Roles on userRole.RoleId equals role.Id
                where role.Name == "End-user"
                select account.ApplicationUserId)
            .FirstAsync();
        var assignedZoneAdminId = await db.Zones
            .Where(zone => zone.AssignedAdminId.HasValue)
            .Select(zone => zone.AssignedAdminId!.Value)
            .FirstAsync();

        Assert.Equal(
            UserRoleChangeError.RoleChangeNotAllowed,
            await service.UpdateRoleAsync(
                enterpriseAdminId,
                AssignableUserRole.Consumer,
                actorId));
        Assert.Equal(
            UserRoleChangeError.ConsumerOwnsMeters,
            await service.UpdateRoleAsync(
                consumerWithMeterId,
                AssignableUserRole.ZoneAdmin,
                actorId));
        Assert.Equal(
            UserRoleChangeError.ZoneAdminAssignedToZone,
            await service.UpdateRoleAsync(
                assignedZoneAdminId,
                AssignableUserRole.Consumer,
                actorId));
        Assert.Equal(
            UserRoleChangeError.UserNotFound,
            await service.UpdateRoleAsync(
                Guid.NewGuid(),
                AssignableUserRole.Consumer,
                actorId));
        Assert.Equal(initialAuditCount, await db.AuditLogs.CountAsync());
    }

    private static async Task<ServiceProvider> CreateSeededProviderAsync(
        SqliteConnection connection)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        var provider = services.BuildServiceProvider();
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await db.Database.EnsureCreatedAsync();
        }

        await DevelopmentDataSeeder.SeedAsync(provider);
        return provider;
    }

    private static Task<Guid> GetEnterpriseAdminIdAsync(ApplicationDbContext db)
    {
        return (
                from user in db.Users
                join userRole in db.UserRoles on user.Id equals userRole.UserId
                join role in db.Roles on userRole.RoleId equals role.Id
                where role.Name == "Enterprise Admin"
                select user.Id)
            .SingleAsync();
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string suffix,
        string role)
    {
        var user = new ApplicationUser
        {
            UserName = $"{suffix}@example.invalid",
            Email = $"{suffix}@example.invalid",
            DisplayName = suffix
        };
        var createResult = await userManager.CreateAsync(user);
        Assert.True(createResult.Succeeded, string.Join(", ", createResult.Errors));
        var roleResult = await userManager.AddToRoleAsync(user, role);
        Assert.True(roleResult.Succeeded, string.Join(", ", roleResult.Errors));
        return user;
    }
}
