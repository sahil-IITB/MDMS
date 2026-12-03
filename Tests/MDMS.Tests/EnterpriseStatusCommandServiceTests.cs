using MDMS.API.Development;
using MDMS.Application.Features.Enterprise;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Features.Enterprise;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Tests;

public sealed class EnterpriseStatusCommandServiceTests
{
    [Fact]
    public async Task StatusChanges_PersistAndCreateAuditEntriesOnlyWhenChanged()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var commandService = new EnterpriseStatusCommandService(db);
        var actorId = await GetEnterpriseAdminIdAsync(db);
        var meter = await db.Meters.FirstAsync(item => item.Status == MeterStatus.Active);
        var userId = await (
                from user in db.Users
                join userRole in db.UserRoles on user.Id equals userRole.UserId
                join role in db.Roles on userRole.RoleId equals role.Id
                where role.Name == "End-user" && user.IsActive
                select user.Id)
            .FirstAsync();
        var initialAuditCount = await db.AuditLogs.CountAsync();

        Assert.True(await commandService.UpdateMeterStatusAsync(
            meter.Id,
            MeterStatus.Deactivated,
            actorId));
        Assert.True(await commandService.UpdateMeterStatusAsync(
            meter.Id,
            MeterStatus.Deactivated,
            actorId));
        Assert.True(await commandService.UpdateUserStatusAsync(
            userId,
            isActive: false,
            actorId));
        Assert.True(await commandService.UpdateUserStatusAsync(
            userId,
            isActive: false,
            actorId));
        Assert.False(await commandService.UpdateMeterStatusAsync(
            Guid.NewGuid(),
            MeterStatus.Active,
            actorId));
        Assert.False(await commandService.UpdateUserStatusAsync(
            Guid.NewGuid(),
            isActive: true,
            actorId));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            commandService.UpdateMeterStatusAsync(
                meter.Id,
                MeterStatus.Pending,
                actorId));

        await using var verificationScope = provider.CreateAsyncScope();
        var verificationDb =
            verificationScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(
            MeterStatus.Deactivated,
            (await verificationDb.Meters.SingleAsync(item => item.Id == meter.Id)).Status);
        Assert.False((await verificationDb.Users.SingleAsync(user => user.Id == userId)).IsActive);
        Assert.Equal(initialAuditCount + 2, await verificationDb.AuditLogs.CountAsync());
        Assert.Equal(
            1,
            await verificationDb.AuditLogs.CountAsync(log =>
                log.Action == "Changed meter status"));
        Assert.Equal(
            1,
            await verificationDb.AuditLogs.CountAsync(log =>
                log.Action == "Changed user status"));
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
}
