using MDMS.Application.Features.Alerts;
using MDMS.Application.Features.AuditLogs;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Features.Alerts;
using MDMS.Infrastructure.Features.AuditLogs;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MDMS.Tests;

public sealed class EnterpriseQueryServiceTests
{
    [Fact]
    public async Task AlertsAreSortedAndPagedBeforeDtoProjection()
    {
        await using var dbContext = await CreateDbContextAsync();
        var zone = new Zone { Id = Guid.NewGuid(), Name = "North" };
        dbContext.Zones.Add(zone);
        dbContext.Alerts.AddRange(
            new Alert
            {
                Id = Guid.NewGuid(),
                AlertCode = "ALERT-002",
                ZoneId = zone.Id,
                Type = "Voltage",
                Message = "Second alert",
                CreatedAt = DateTimeOffset.UtcNow
            },
            new Alert
            {
                Id = Guid.NewGuid(),
                AlertCode = "ALERT-001",
                ZoneId = zone.Id,
                Type = "Voltage",
                Message = "First alert",
                CreatedAt = DateTimeOffset.UtcNow
            });
        await dbContext.SaveChangesAsync();

        var service = new AlertQueryService(dbContext);
        var result = await service.GetAlertsAsync(new AlertListQuery(
            null,
            1,
            1,
            null,
            null,
            null,
            false,
            AlertSortField.AlertCode,
            false));

        Assert.Equal(2, result.Total);
        Assert.Equal("ALERT-001", Assert.Single(result.Items).AlertCode);
    }

    [Fact]
    public async Task AuditLogsAreSortedAndPagedBeforeDtoProjection()
    {
        await using var dbContext = await CreateDbContextAsync();
        dbContext.AuditLogs.AddRange(
            new AuditLog
            {
                Id = Guid.NewGuid(),
                LogCode = "LOG-002",
                Timestamp = DateTimeOffset.UtcNow,
                UserDisplayName = "Admin",
                Action = "Updated",
                Resource = "Zone",
                Status = AuditLogStatus.Success
            },
            new AuditLog
            {
                Id = Guid.NewGuid(),
                LogCode = "LOG-001",
                Timestamp = DateTimeOffset.UtcNow,
                UserDisplayName = "Admin",
                Action = "Created",
                Resource = "Zone",
                Status = AuditLogStatus.Success
            });
        await dbContext.SaveChangesAsync();

        var service = new AuditLogQueryService(dbContext);
        var result = await service.GetAuditLogsAsync(new AuditLogListQuery(
            1,
            1,
            null,
            null,
            null,
            null,
            null,
            AuditLogSortField.LogCode,
            false));

        Assert.Equal(2, result.Total);
        Assert.Equal("LOG-001", Assert.Single(result.Items).LogCode);
    }

    private static async Task<ApplicationDbContext> CreateDbContextAsync()
    {
        var dbContext = new ApplicationDbContext(
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite("Data Source=:memory:")
                .Options);
        await dbContext.Database.OpenConnectionAsync();
        await dbContext.Database.EnsureCreatedAsync();
        return dbContext;
    }
}
