using MDMS.API.Development;
using MDMS.Application.Features.Meters;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Features.Meters;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Tests;

public sealed class MeterCommandServiceTests
{
    [Fact]
    public async Task CreateAndUpdate_PersistOnlyAllowedFieldsAndAuditChanges()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var service = new MeterCommandService(db);
        var zone = await db.Zones.FirstAsync(item => item.Status == ZoneStatus.Active);
        var owner = await GetConsumerForZoneAsync(db, zone.Id);
        var actorId = await GetEnterpriseAdminIdAsync(db);
        var installedOn = new DateOnly(2026, 1, 15);
        var initialAuditCount = await db.AuditLogs.CountAsync();

        var created = await service.CreateAsync(
            new MeterMutationDto(
                "  mtr-test-001 ",
                owner.Id,
                zone.Id,
                "  15 Main Street  ",
                installedOn,
                " Residential "),
            actorId);

        Assert.Null(created.Error);
        Assert.NotNull(created.Meter);
        Assert.Equal("MTR-TEST-001", created.Meter.MeterNo);
        Assert.Equal("15 Main Street", created.Meter.Address);
        Assert.Equal("Residential", created.Meter.Tariff);
        Assert.Equal("Active", created.Meter.Status);
        Assert.Equal(owner.Id, created.Meter.OwnerId);
        Assert.Equal(zone.Id, created.Meter.ZoneId);
        Assert.Equal(installedOn, created.Meter.InstalledOn);

        var updated = await service.UpdateAsync(
            created.Meter.Id,
            new MeterUpdateDto("Updated address", "Commercial"),
            actorId);

        Assert.Null(updated.Error);
        Assert.NotNull(updated.Meter);
        Assert.Equal("Updated address", updated.Meter.Address);
        Assert.Equal("Commercial", updated.Meter.Tariff);
        Assert.Equal(created.Meter.OwnerId, updated.Meter.OwnerId);
        Assert.Equal(created.Meter.ZoneId, updated.Meter.ZoneId);
        Assert.Equal(created.Meter.InstalledOn, updated.Meter.InstalledOn);
        Assert.Equal(initialAuditCount + 2, await db.AuditLogs.CountAsync());
        Assert.Equal(1, await db.AuditLogs.CountAsync(log => log.Action == "Created meter"));
        Assert.Equal(1, await db.AuditLogs.CountAsync(log => log.Action == "Updated meter"));
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateMetersAndInvalidOwnerZoneRelationships()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var service = new MeterCommandService(db);
        var actorId = await GetEnterpriseAdminIdAsync(db);
        var firstZone = await db.Zones.FirstAsync(item => item.Status == ZoneStatus.Active);
        var differentZone = await db.Zones
            .FirstAsync(item => item.Id != firstZone.Id && item.Status == ZoneStatus.Active);
        var firstOwner = await GetConsumerForZoneAsync(db, firstZone.Id);
        var otherZoneOwner = await GetConsumerForZoneAsync(db, differentZone.Id);
        var input = new MeterMutationDto(
            "MTR-UNIQUE-001",
            firstOwner.Id,
            firstZone.Id,
            "Address",
            new DateOnly(2026, 1, 15),
            "Residential");
        var existing = await service.CreateAsync(input, actorId);
        var duplicate = await service.CreateAsync(input, actorId);
        var ownerFromOtherZone = await service.CreateAsync(
            input with { MeterNo = "MTR-WRONG-ZONE", OwnerId = otherZoneOwner.Id },
            actorId);

        Assert.Null(existing.Error);
        Assert.Equal(MeterCommandError.MeterNumberAlreadyExists, duplicate.Error);
        Assert.Equal(
            MeterCommandError.ConsumerMustBelongToSelectedZone,
            ownerFromOtherZone.Error);
    }

    [Fact]
    public async Task CreateAsync_RejectsInactiveZoneAndNonConsumerOwner()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var service = new MeterCommandService(db);
        var actorId = await GetEnterpriseAdminIdAsync(db);
        var zone = await db.Zones.FirstAsync(item => item.Status == ZoneStatus.Active);
        var owner = await GetConsumerForZoneAsync(db, zone.Id);

        zone.Status = ZoneStatus.Deactivated;
        await db.SaveChangesAsync();
        var inactiveZoneResult = await service.CreateAsync(
            new MeterMutationDto(
                "MTR-INACTIVE-ZONE",
                owner.Id,
                zone.Id,
                "Address",
                new DateOnly(2026, 1, 15),
                "Residential"),
            actorId);

        zone.Status = ZoneStatus.Active;
        var zoneAdminId = zone.AssignedAdminId;
        Assert.NotNull(zoneAdminId);
        await db.SaveChangesAsync();
        var nonConsumerResult = await service.CreateAsync(
            new MeterMutationDto(
                "MTR-ZONE-ADMIN",
                zoneAdminId.Value,
                zone.Id,
                "Address",
                new DateOnly(2026, 1, 15),
                "Residential"),
            actorId);

        Assert.Equal(MeterCommandError.ZoneInactive, inactiveZoneResult.Error);
        Assert.Equal(
            MeterCommandError.ConsumerNotFound,
            nonConsumerResult.Error);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNotFoundForUnknownMeter()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var provider = await CreateSeededProviderAsync(connection);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var service = new MeterCommandService(db);
        var actorId = await GetEnterpriseAdminIdAsync(db);

        var result = await service.UpdateAsync(
            Guid.NewGuid(),
            new MeterUpdateDto("Address", "Residential"),
            actorId);

        Assert.Equal(MeterCommandError.MeterNotFound, result.Error);
    }

    private static async Task<ApplicationUser> GetConsumerForZoneAsync(
        ApplicationDbContext db,
        Guid zoneId)
    {
        var consumerId = await (
                from user in db.Users
                join userRole in db.UserRoles on user.Id equals userRole.UserId
                join role in db.Roles on userRole.RoleId equals role.Id
                where role.Name == "End-user" &&
                    user.ZoneId == zoneId &&
                    user.IsActive
                select user.Id)
            .FirstAsync();
        return await db.Users.SingleAsync(user => user.Id == consumerId);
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
