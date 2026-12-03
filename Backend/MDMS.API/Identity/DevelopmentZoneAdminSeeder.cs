using MDMS.Domain.Enums;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.API.Identity;

internal static class DevelopmentZoneAdminSeeder
{
    private static readonly string[] DefaultServiceAreas =
    [
        "Kadri Hills",
        "Bejai",
        "Urwa",
        "Kottara Chowki",
        "Derebail",
        "Kulshekar",
        "Ashok Nagar",
        "Lalbagh",
        "Bendoor",
        "Falnir",
        "Bondel",
        "Kadri Kambla"
    ];

    public static async Task SeedAsync(ApplicationDbContext dbContext, ApplicationUser user)
    {
        var zone = await dbContext.Zones
            .Include(item => item.ServiceAreas)
            .Include(item => item.TeamMembers)
            .Include(item => item.Meters)
                .ThenInclude(meter => meter.Readings)
            .Include(item => item.Alerts)
            .SingleOrDefaultAsync(item => item.AdministratorUserId == user.Id);

        if (zone is null)
        {
            zone = new Zone
            {
                Id = Guid.NewGuid(),
                AdministratorUserId = user.Id,
                AssignedAdminId = user.Id,
                Name = "Mangalore North",
                Code = $"DEV-{user.Id.ToString("N")[..8].ToUpperInvariant()}",
                ZoneCode = $"DEV-{user.Id.ToString("N")[..8].ToUpperInvariant()}",
                Region = "Karnataka · Coastal",
                Location = "Karnataka · Coastal",
                CreatedAt = DateTimeOffset.UtcNow
            };
            foreach (var name in DefaultServiceAreas)
            {
                zone.ServiceAreas.Add(new ZoneServiceArea
                {
                    Id = Guid.NewGuid(),
                    Name = name
                });
            }

            dbContext.Zones.Add(zone);
        }

        if (zone.TeamMembers.All(member => member.ApplicationUserId != user.Id))
        {
            zone.TeamMembers.Add(new ZoneTeamMember
            {
                Id = Guid.NewGuid(),
                ApplicationUserId = user.Id,
                Name = user.DisplayName,
                Email = user.Email ?? user.UserName ?? string.Empty,
                Phone = user.PhoneNumber ?? string.Empty,
                Role = "Zone Admin",
                Status = "Active",
                LastActiveAt = DateTimeOffset.UtcNow,
                JoinedOn = DateOnly.FromDateTime(DateTime.UtcNow)
            });
        }

        if (zone.Meters.Count == 0)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var firstMeter = new Meter
            {
                Id = Guid.NewGuid(),
                CustomerAccountId = null,
                ZoneId = zone.Id,
                MeterNumber = $"DEV-{user.Id.ToString("N")[..8].ToUpperInvariant()}-01",
                CustomerName = "Demo customer",
                CustomerEmail = "customer@example.test",
                ServiceAddress = "12, Kadri Hills, Mangalore",
                MeterType = "Smart meter",
                Status = MeterStatus.Active,
                IsActive = true,
                LastReadingKwh = 16743.2m,
                LastSyncAt = DateTimeOffset.UtcNow,
                MonthlyUsageKwh = 348.9m,
                InstalledOn = today.AddYears(-2),
                TariffPlan = "Residential · Standard"
            };
            var secondMeter = new Meter
            {
                Id = Guid.NewGuid(),
                CustomerAccountId = null,
                ZoneId = zone.Id,
                MeterNumber = $"DEV-{user.Id.ToString("N")[..8].ToUpperInvariant()}-02",
                CustomerName = "Sample account",
                CustomerEmail = "sample@example.test",
                ServiceAddress = "8, Bejai Main Road, Mangalore",
                MeterType = "Prepaid meter",
                Status = MeterStatus.Offline,
                IsActive = true,
                LastReadingKwh = 12538.6m,
                LastSyncAt = DateTimeOffset.UtcNow.AddHours(-18),
                MonthlyUsageKwh = 292.4m,
                InstalledOn = today.AddYears(-1),
                TariffPlan = "Residential · Standard"
            };
            for (var daysAgo = 29; daysAgo >= 0; daysAgo--)
            {
                var day = today.AddDays(-daysAgo);
                var consumption = 11m + (daysAgo % 7) * 0.8m;
                firstMeter.Readings.Add(new MeterReading
                {
                    Id = Guid.NewGuid(),
                    MeterId = firstMeter.Id,
                    RecordedAt = new DateTimeOffset(
                        day.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc)),
                    ReadingKwh = firstMeter.LastReadingKwh - (daysAgo * 15m),
                    ConsumptionKwh = consumption,
                    Notes = "Development zone meter reading",
                    Signal = daysAgo % 9 == 0 ? "Fair" : "Good"
                });
            }

            zone.Meters.Add(firstMeter);
            zone.Meters.Add(secondMeter);
        }

        if (zone.Alerts.Count == 0)
        {
            zone.Alerts.Add(new ZoneAlert
            {
                Id = Guid.NewGuid(),
                Title = "Meter stopped reporting",
                Detail = "No reading has been received for more than 16 hours.",
                MeterNumber = $"DEV-{user.Id.ToString("N")[..8].ToUpperInvariant()}-02",
                Location = "Bejai",
                Severity = "Warning",
                Status = "Open",
                CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-20)
            });
            zone.Alerts.Add(new ZoneAlert
            {
                Id = Guid.NewGuid(),
                Title = "Usage above zone average",
                Detail = "Daily consumption is above the configured alert threshold.",
                MeterNumber = $"DEV-{user.Id.ToString("N")[..8].ToUpperInvariant()}-01",
                Location = "Kadri Hills",
                Severity = "Info",
                Status = "Acknowledged",
                CreatedAt = DateTimeOffset.UtcNow.AddHours(-3)
            });
        }

        await dbContext.SaveChangesAsync();
    }
}
