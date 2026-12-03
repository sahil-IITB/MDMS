using MDMS.API.Controllers.Enterprise;
using MDMS.Application.Features.Settings;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Tests;

public sealed class EnterpriseSettingsControllerTests
{
    [Fact]
    public async Task Update_MapsNestedSettings()
    {
        var service = new StubEnterpriseSettingsService();
        var controller = new EnterpriseSettingsController(service);

        var result = await controller.Update(
            new EnterpriseSettingsUpdateRequest
            {
                DataRetention = new DataRetentionSettingsRequest
                {
                    MeterReadingsMonths = 24,
                    BillsYears = 7
                },
                Policies = new EnterprisePolicySettingsRequest
                {
                    AutoLogoutMinutes = 30,
                    AuditLogRetentionDays = 365
                },
                Localisation = new LocalisationSettingsRequest
                {
                    TimeZone = "Asia/Kolkata",
                    DefaultLanguage = "en-IN",
                    Currency = "INR"
                },
                Notifications = new NotificationSettingsRequest
                {
                    EmailEnabled = true,
                    SmsEnabled = false,
                    PushEnabled = true,
                    CriticalAlertsOnly = false
                }
            },
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.NotNull(service.LastUpdate);
        Assert.Equal(24, service.LastUpdate.DataRetention.MeterReadingsMonths);
        Assert.Equal("en-IN", service.LastUpdate.Localisation.DefaultLanguage);
        Assert.True(service.LastUpdate.Notifications.PushEnabled);
    }

    private sealed class StubEnterpriseSettingsService : IEnterpriseSettingsService
    {
        public EnterpriseSettingsDto? LastUpdate { get; private set; }

        public Task<EnterpriseSettingsDto?> GetAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<EnterpriseSettingsDto?>(null);
        }

        public Task<EnterpriseSettingsDto?> UpdateAsync(
            EnterpriseSettingsDto settings,
            CancellationToken cancellationToken = default)
        {
            LastUpdate = settings;
            return Task.FromResult<EnterpriseSettingsDto?>(settings);
        }
    }
}
