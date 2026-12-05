using MDMS.Application.Features.Settings;
using MDMS.Infrastructure.Features.Settings;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MDMS.Tests;

public sealed class EnterpriseSettingsServiceTests
{
    [Fact]
    public async Task GetAsyncReturnsDefaultsWhenSettingsAreNotConfigured()
    {
        await using var dbContext = CreateDbContext();
        var service = new EnterpriseSettingsService(dbContext);

        var settings = await service.GetAsync();

        Assert.NotNull(settings);
        Assert.Equal(24, settings.DataRetention.MeterReadingsMonths);
        Assert.Equal(7, settings.DataRetention.BillsYears);
        Assert.Equal(30, settings.Policies.AutoLogoutMinutes);
        Assert.Equal(365, settings.Policies.AuditLogRetentionDays);
        Assert.Equal("Asia/Kolkata", settings.Localisation.TimeZone);
        Assert.Equal("en-IN", settings.Localisation.DefaultLanguage);
        Assert.Equal("INR", settings.Localisation.Currency);
    }

    [Fact]
    public async Task UpdateAsyncCreatesSettingsWhenTheyAreNotConfigured()
    {
        await using var dbContext = CreateDbContext();
        var service = new EnterpriseSettingsService(dbContext);
        var update = new EnterpriseSettingsDto(
            new DataRetentionSettingsDto(18, 5),
            new EnterprisePolicySettingsDto(45, 730),
            new LocalisationSettingsDto("UTC", "en", "USD"),
            new NotificationSettingsDto(false, true, true, true));

        var result = await service.UpdateAsync(update);

        Assert.Equal(update, result);
        Assert.Equal(1, await dbContext.EnterpriseSettings.CountAsync());
        Assert.Equal(update, await service.GetAsync());
    }

    private static ApplicationDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
}
