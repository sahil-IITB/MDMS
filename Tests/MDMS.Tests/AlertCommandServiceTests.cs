using MDMS.API.Development;
using MDMS.Application.Features.Alerts;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Features.Alerts;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Tests;

public sealed class AlertCommandServiceTests
{
    [Fact]
    public async Task UpdateStatusAsync_EnforcesTransitionsAndAuditsSuccessfulChanges()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var service = new AlertCommandService(db);
        var actorId = await GetEnterpriseAdminIdAsync(db);
        var alert = await db.Alerts.FirstAsync(item => item.Status == AlertStatus.Open);
        var initialAuditCount = await db.AuditLogs.CountAsync();

        var acknowledged = await service.UpdateStatusAsync(
            alert.Id,
            AlertStatus.Acknowledged,
            actorId);
        var resolved = await service.UpdateStatusAsync(
            alert.Id,
            AlertStatus.Resolved,
            actorId);
        var invalidReacknowledgement = await service.UpdateStatusAsync(
            alert.Id,
            AlertStatus.Acknowledged,
            actorId);
        var missing = await service.UpdateStatusAsync(
            Guid.NewGuid(),
            AlertStatus.Resolved,
            actorId);

        Assert.Null(acknowledged.Error);
        Assert.Null(resolved.Error);
        Assert.Equal(
            AlertCommandError.InvalidStatusTransition,
            invalidReacknowledgement.Error);
        Assert.Equal(AlertCommandError.AlertNotFound, missing.Error);

        await using var verificationScope = provider.CreateAsyncScope();
        var verificationDb =
            verificationScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(
            AlertStatus.Resolved,
            (await verificationDb.Alerts.SingleAsync(item => item.Id == alert.Id)).Status);
        Assert.Equal(initialAuditCount + 2, await verificationDb.AuditLogs.CountAsync());
        Assert.Equal(
            1,
            await verificationDb.AuditLogs.CountAsync(log =>
                log.Action == "Acknowledged alert" &&
                log.Resource.Contains(alert.AlertCode)));
        Assert.Equal(
            1,
            await verificationDb.AuditLogs.CountAsync(log =>
                log.Action == "Resolved alert" &&
                log.Resource.Contains(alert.AlertCode)));
    }

    [Fact]
    public async Task UpdateStatusAsync_RejectsOpenAsATargetStatus()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var service = new AlertCommandService(db);
        var actorId = await GetEnterpriseAdminIdAsync(db);
        var alert = await db.Alerts.FirstAsync();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.UpdateStatusAsync(alert.Id, AlertStatus.Open, actorId));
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
