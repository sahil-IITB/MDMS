using MDMS.Application.Features.Zones;
using MDMS.Application.Features.Auth;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using MDMS.Infrastructure.Services;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace MDMS.Tests;

public sealed class ZoneAdminServiceTests
{
    [Fact]
    public async Task MeterQueriesOnlyReturnMetersFromTheSignedInAdministratorsZone()
    {
        await using var dbContext = CreateDbContext();
        var administrator = CreateUser();
        var otherAdministrator = CreateUser();
        var zone = CreateZone(administrator.Id);
        var otherZone = CreateZone(otherAdministrator.Id);
        var zoneMeter = CreateMeter(zone.Id, "ZONE-001");
        var otherZoneMeter = CreateMeter(otherZone.Id, "ZONE-002");
        dbContext.Users.AddRange(administrator, otherAdministrator);
        dbContext.Zones.AddRange(zone, otherZone);
        dbContext.Meters.AddRange(zoneMeter, otherZoneMeter);
        await dbContext.SaveChangesAsync();

        using var provider = CreateIdentityProvider(dbContext);
        var service = CreateService(dbContext, provider);

        var meters = await service.GetMetersAsync(administrator.Id, CancellationToken.None);
        var foreignMeter = await service.GetMeterAsync(
            administrator.Id,
            otherZoneMeter.Id,
            CancellationToken.None);

        Assert.NotNull(meters);
        Assert.Single(meters);
        Assert.Equal(zoneMeter.Id.ToString(), meters[0].Id);
        Assert.Null(foreignMeter);
    }

    [Fact]
    public async Task MeterCreationAssignsTheCustomerAndBulkStatusChangesStayWithinTheZone()
    {
        await using var db = CreateDbContext();
        var admin = CreateUser();
        var otherAdmin = CreateUser();
        var customer = CreateUser();
        customer.Email = "consumer@example.test";
        customer.NormalizedEmail = "CONSUMER@EXAMPLE.TEST";
        var zone = CreateZone(admin.Id);
        var otherZone = CreateZone(otherAdmin.Id);
        var account = new CustomerAccount { Id = Guid.NewGuid(), ApplicationUserId = customer.Id, ZoneId = zone.Id };
        var foreignMeter = CreateMeter(otherZone.Id, "FOREIGN");
        db.Users.AddRange(admin, otherAdmin, customer);
        db.Zones.AddRange(zone, otherZone);
        db.CustomerAccounts.Add(account);
        db.Meters.Add(foreignMeter);
        await db.SaveChangesAsync();

        using var provider = CreateIdentityProvider(db);
        var service = CreateService(db, provider);
        var request = new ZoneMeterCreateRequest("LOCAL", "Ignored name", customer.Email, "Test address",
            "Smart meter", "Residential · Standard");
        var result = await service.CreateMeterAsync(admin.Id, request, CancellationToken.None);
        Assert.NotNull(result);
        var id = Guid.Parse(result.Id);
        Assert.Equal(account.Id, (await db.Meters.FindAsync(id))!.CustomerAccountId);
        Assert.Null(await service.SetMeterStatusAsync(admin.Id, [id, foreignMeter.Id], false, CancellationToken.None));

        var active = await service.GetMeterPageAsync(admin.Id, new ZoneTableQuery(1, 8, null, "Active", null, null, false), CancellationToken.None);
        Assert.NotNull(active);
        Assert.Equal(result.Id, Assert.Single(active.Items).Id);
        var changed = await service.SetMeterStatusAsync(admin.Id, [id], false, CancellationToken.None);
        Assert.NotNull(changed);
        Assert.Equal("Deactivated", Assert.Single(changed).Status);
        Assert.True((await db.Meters.FindAsync(foreignMeter.Id))!.IsActive);
    }

    [Fact]
    public async Task ConsumerQueriesReturnOnlyAccountsFromTheSignedInAdministratorsZone()
    {
        await using var dbContext = CreateDbContext();
        var administrator = CreateUser();
        var otherAdministrator = CreateUser();
        var activeConsumer = CreateUser();
        activeConsumer.DisplayName = "Active consumer";
        activeConsumer.Email = "active@example.test";
        activeConsumer.PhoneNumber = "+1 555 0100";
        var inactiveConsumer = CreateUser();
        inactiveConsumer.DisplayName = "Inactive consumer";
        inactiveConsumer.Email = "inactive@example.test";
        inactiveConsumer.IsActive = false;
        var foreignConsumer = CreateUser();
        foreignConsumer.DisplayName = "Foreign consumer";
        var zone = CreateZone(administrator.Id);
        var otherZone = CreateZone(otherAdministrator.Id);
        var activeAccount = new CustomerAccount
        {
            Id = Guid.NewGuid(),
            ApplicationUserId = activeConsumer.Id,
            ZoneId = zone.Id,
            ZoneName = zone.Name,
            IsActive = true
        };
        var inactiveAccount = new CustomerAccount
        {
            Id = Guid.NewGuid(),
            ApplicationUserId = inactiveConsumer.Id,
            ZoneId = zone.Id,
            ZoneName = zone.Name,
            IsActive = true
        };
        var foreignAccount = new CustomerAccount
        {
            Id = Guid.NewGuid(),
            ApplicationUserId = foreignConsumer.Id,
            ZoneId = otherZone.Id,
            ZoneName = otherZone.Name,
            IsActive = true
        };
        var activeMeter = CreateMeter(zone.Id, "ZONE-004");
        activeMeter.CustomerAccountId = activeAccount.Id;
        dbContext.Users.AddRange(
            administrator,
            otherAdministrator,
            activeConsumer,
            inactiveConsumer,
            foreignConsumer);
        dbContext.Zones.AddRange(zone, otherZone);
        dbContext.CustomerAccounts.AddRange(activeAccount, inactiveAccount, foreignAccount);
        dbContext.Meters.Add(activeMeter);
        await dbContext.SaveChangesAsync();

        using var provider = CreateIdentityProvider(dbContext);
        var service = CreateService(dbContext, provider);

        var consumers = await service.GetConsumersAsync(administrator.Id, CancellationToken.None);

        Assert.NotNull(consumers);
        Assert.Equal(2, consumers.Count);
        var activeResult = Assert.Single(consumers, consumer => consumer.Id == activeConsumer.Id.ToString());
        Assert.Equal("Active", activeResult.Status);
        Assert.Equal(1, activeResult.MeterCount);
        Assert.Equal(activeConsumer.PhoneNumber, activeResult.Phone);
        var inactiveResult = Assert.Single(consumers, consumer => consumer.Id == inactiveConsumer.Id.ToString());
        Assert.Equal("Inactive", inactiveResult.Status);
        Assert.Equal(0, inactiveResult.MeterCount);
    }

    [Fact]
    public async Task AlertStatusCannotBeChangedAcrossZoneBoundaries()
    {
        await using var dbContext = CreateDbContext();
        var administrator = CreateUser();
        var otherAdministrator = CreateUser();
        var zone = CreateZone(administrator.Id);
        var otherZone = CreateZone(otherAdministrator.Id);
        var foreignAlert = new ZoneAlert
        {
            Id = Guid.NewGuid(),
            ZoneId = otherZone.Id,
            Title = "Foreign alert",
            Detail = "Must not be visible to the first administrator.",
            MeterNumber = "ZONE-002",
            Location = "Other area",
            Severity = "Warning",
            Status = "Open",
            CreatedAt = DateTimeOffset.UtcNow
        };
        dbContext.Users.AddRange(administrator, otherAdministrator);
        dbContext.Zones.AddRange(zone, otherZone);
        dbContext.ZoneAlerts.Add(foreignAlert);
        await dbContext.SaveChangesAsync();

        using var provider = CreateIdentityProvider(dbContext);
        var service = CreateService(dbContext, provider);

        var result = await service.UpdateAlertStatusAsync(
            administrator.Id,
            foreignAlert.Id,
            "Resolved",
            CancellationToken.None);

        Assert.Null(result);
        Assert.Equal("Open", foreignAlert.Status);
    }

    [Fact]
    public async Task MeterSyncRequestIsPersistedForTheZoneMeter()
    {
        await using var dbContext = CreateDbContext();
        var administrator = CreateUser();
        var zone = CreateZone(administrator.Id);
        var meter = CreateMeter(zone.Id, "ZONE-003");
        dbContext.Users.Add(administrator);
        dbContext.Zones.Add(zone);
        dbContext.Meters.Add(meter);
        await dbContext.SaveChangesAsync();

        using var provider = CreateIdentityProvider(dbContext);
        var service = CreateService(dbContext, provider);

        var request = await service.RequestMeterSyncAsync(
            administrator.Id,
            meter.Id,
            CancellationToken.None);

        Assert.NotNull(request);
        Assert.Equal("Sync", request.Type);
        Assert.Equal("Queued", request.Status);
        Assert.Equal(1, await dbContext.ZoneMeterOperations.CountAsync());
    }

    [Fact]
    public async Task CreatingAConsumerEmailsAWorkingPasswordSetupLink()
    {
        await using var db = CreateDbContext();
        var administrator = CreateUser();
        var zone = CreateZone(administrator.Id);
        db.Users.Add(administrator);
        db.Zones.Add(zone);
        await db.SaveChangesAsync();

        using var provider = CreateIdentityProvider(db);
        var service = CreateService(db, provider);
        const string email = "new.consumer@example.test";
        var created = await service.CreateConsumerAsync(administrator.Id, "New consumer", email, "9000000001", CancellationToken.None);

        Assert.NotNull(created);
        Assert.True(created.CredentialsSent);
        var sender = Assert.IsType<TestPasswordResetEmailSender>(provider.GetRequiredService<IPasswordResetEmailSender>());
        Assert.Equal(email, sender.SetupEmail);
        var link = new Uri(Assert.IsType<string>(sender.SetupLink));
        Assert.StartsWith("/reset-password/", link.AbsolutePath);
        Assert.Equal(email, QueryHelpers.ParseQuery(link.Query)["email"].ToString());

        var users = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = Assert.IsType<ApplicationUser>(await users.FindByEmailAsync(email));
        Assert.True(await users.IsInRoleAsync(user, "End-user"));
        Assert.False(await users.HasPasswordAsync(user));
        var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(link.Segments[^1]));
        const string password = "New-Consumer-Setup9!";
        Assert.True((await users.ResetPasswordAsync(user, token, password)).Succeeded);
        Assert.True(await users.CheckPasswordAsync(user, password));
        Assert.Equal(zone.Id, (await db.CustomerAccounts.SingleAsync()).ZoneId);
    }

    private static ApplicationDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options);

    private static ApplicationUser CreateUser() => new()
    {
        Id = Guid.NewGuid(),
        UserName = $"{Guid.NewGuid():N}@example.test",
        Email = $"{Guid.NewGuid():N}@example.test",
        DisplayName = "Zone Admin",
        IsActive = true
    };

    private static Zone CreateZone(Guid administratorId) => new()
    {
        Id = Guid.NewGuid(),
        AdministratorUserId = administratorId,
        AssignedAdminId = administratorId,
        Name = "Test zone",
        Code = $"TEST-{Guid.NewGuid():N}",
        ZoneCode = $"TEST-{Guid.NewGuid():N}",
        Region = "Test region"
    };

    private static Meter CreateMeter(Guid zoneId, string meterNumber) => new()
    {
        Id = Guid.NewGuid(),
        CustomerAccountId = null,
        ZoneId = zoneId,
        MeterNumber = meterNumber,
        CustomerName = "Test customer",
        CustomerEmail = "customer@example.test",
        ServiceAddress = "1 Test street",
        MeterType = "Smart meter",
        Status = MeterStatus.Active,
        IsActive = true,
        InstalledOn = new DateOnly(2026, 1, 1),
        TariffPlan = "Residential · Standard"
    };

    private static ServiceProvider CreateIdentityProvider(ApplicationDbContext dbContext)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped(_ => dbContext);
        services.AddSingleton<IDataProtectionProvider, EphemeralDataProtectionProvider>();
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
        services.AddSingleton<IPasswordResetEmailSender, TestPasswordResetEmailSender>();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:PasswordReset:ResetPageUrl"] = "https://mdms.example.test/reset-password"
            }).Build());
        return services.BuildServiceProvider();
    }

    private static ZoneAdminService CreateService(
        ApplicationDbContext dbContext,
        ServiceProvider provider) =>
        new(
            dbContext,
            provider.GetRequiredService<UserManager<ApplicationUser>>(),
            provider.GetRequiredService<RoleManager<IdentityRole<Guid>>>(),
            provider.GetRequiredService<IPasswordResetEmailSender>(),
            provider.GetRequiredService<IConfiguration>(),
            TimeProvider.System,
            provider.GetRequiredService<ILogger<ZoneAdminService>>());

    private sealed class TestPasswordResetEmailSender : IPasswordResetEmailSender
    {
        public string? SetupEmail { get; private set; }
        public string? SetupLink { get; private set; }

        public Task SendAccountSetupLinkAsync(string email, string setupLink, CancellationToken cancellationToken = default)
        {
            SetupEmail = email;
            SetupLink = setupLink;
            return Task.CompletedTask;
        }

        public Task SendCredentialsAsync(string email, string password) => Task.CompletedTask;

        public Task SendPasswordResetLinkAsync(
            string email,
            string resetLink,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
