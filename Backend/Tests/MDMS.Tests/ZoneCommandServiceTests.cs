using MDMS.API.Development;
using MDMS.Application.Features.Zones;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Features.Zones;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Tests;

public sealed class ZoneCommandServiceTests
{
    [Fact]
    public async Task CreateAndUpdate_PersistZoneAdminStatusAndAuditChanges()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var commandService = new ZoneCommandService(db, new ZoneQueryService(db));
        var actorId = await GetEnterpriseAdminIdAsync(db);
        var firstAdmin = await CreateZoneAdminAsync(userManager, "zone-admin-new@test.local");

        var created = await commandService.CreateAsync(
            new ZoneMutationDto(
                "New Zone",
                firstAdmin.Id,
                "New Location",
                "123456",
                "New zone description"),
            actorId);

        Assert.Null(created.Error);
        Assert.NotNull(created.Zone);
        Assert.Equal("ZN-005", created.Zone.ZoneCode);
        Assert.Equal(firstAdmin.Id, created.Zone.AdminId);
        Assert.Equal("New Location", created.Zone.Location);
        Assert.Equal(created.Zone.Id, firstAdmin.ZoneId);

        var secondAdmin = await CreateZoneAdminAsync(userManager, "zone-admin-next@test.local");
        var updated = await commandService.UpdateAsync(
            created.Zone.Id,
            new ZoneMutationDto(
                "Updated Zone",
                secondAdmin.Id,
                "Updated Location",
                "654321",
                "Updated description"),
            actorId);

        Assert.Null(updated.Error);
        Assert.NotNull(updated.Zone);
        Assert.Equal("Updated Zone", updated.Zone.Name);
        Assert.Equal(secondAdmin.Id, updated.Zone.AdminId);
        Assert.Null(firstAdmin.ZoneId);
        Assert.Equal(created.Zone.Id, secondAdmin.ZoneId);

        var statusUpdated = await commandService.UpdateStatusAsync(
            created.Zone.Id,
            ZoneStatus.Deactivated,
            actorId);

        Assert.Null(statusUpdated.Error);
        Assert.Equal("Deactivated", statusUpdated.Zone!.Status);
        Assert.Equal(33, await db.AuditLogs.CountAsync());
        Assert.Equal(
            1,
            await db.AuditLogs.CountAsync(log =>
                log.Action == "Created zone" &&
                log.Resource.Contains("ZN-005")));
        Assert.Equal(
            1,
            await db.AuditLogs.CountAsync(log => log.Action == "Updated zone"));
        Assert.Equal(
            1,
            await db.AuditLogs.CountAsync(log => log.Action == "Changed zone status"));
    }

    [Fact]
    public async Task CreateAsync_RejectsAssignedOrNonZoneAdminUsers()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var commandService = new ZoneCommandService(db, new ZoneQueryService(db));
        var actorId = await GetEnterpriseAdminIdAsync(db);
        var assignedAdminId = await db.Zones
            .Where(zone => zone.AssignedAdminId.HasValue)
            .Select(zone => zone.AssignedAdminId!.Value)
            .FirstAsync();
        var consumerId = await (
                from user in db.Users
                join userRole in db.UserRoles on user.Id equals userRole.UserId
                join role in db.Roles on userRole.RoleId equals role.Id
                where role.Name == "End-user"
                select user.Id)
            .FirstAsync();
        var existingZoneCount = await db.Zones.CountAsync();

        var assignedResult = await commandService.CreateAsync(
            new ZoneMutationDto(
                "Invalid Zone",
                assignedAdminId,
                "Location",
                "123456",
                string.Empty),
            actorId);
        var nonAdminResult = await commandService.CreateAsync(
            new ZoneMutationDto(
                "Invalid Zone",
                consumerId,
                "Location",
                "123456",
                string.Empty),
            actorId);

        Assert.Equal(ZoneCommandError.AdminAlreadyAssigned, assignedResult.Error);
        Assert.Equal(
            ZoneCommandError.AdminMustHaveZoneAdminRole,
            nonAdminResult.Error);
        Assert.Equal(existingZoneCount, await db.Zones.CountAsync());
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

    private static async Task<ApplicationUser> CreateZoneAdminAsync(
        UserManager<ApplicationUser> userManager,
        string email)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            DisplayName = email,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        var createResult = await userManager.CreateAsync(user, "ZoneAdmin123!");
        Assert.True(
            createResult.Succeeded,
            string.Join("; ", createResult.Errors.Select(error => error.Description)));
        var roleResult = await userManager.AddToRoleAsync(user, "Zone Admin");
        Assert.True(
            roleResult.Succeeded,
            string.Join("; ", roleResult.Errors.Select(error => error.Description)));
        return user;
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
}
