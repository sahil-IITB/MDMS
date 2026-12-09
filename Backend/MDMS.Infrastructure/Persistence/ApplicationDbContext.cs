using MDMS.Infrastructure.Identity;
using MDMS.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Persistence;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<BulkCommandRequest> BulkCommandRequests => Set<BulkCommandRequest>();
    public DbSet<MeterCommand> MeterCommands => Set<MeterCommand>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();
    public DbSet<Meter> Meters => Set<Meter>();
    public DbSet<MeterReading> MeterReadings => Set<MeterReading>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<BillDailyReading> BillDailyReadings => Set<BillDailyReading>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<EndUserNotification> EndUserNotifications => Set<EndUserNotification>();
    public DbSet<ConsumptionAlert> ConsumptionAlerts => Set<ConsumptionAlert>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ZoneSettings> ZoneSettings => Set<ZoneSettings>();
    public DbSet<EnterpriseSettings> EnterpriseSettings => Set<EnterpriseSettings>();
    public DbSet<UserNotificationPreference> UserNotificationPreferences =>
        Set<UserNotificationPreference>();

    public DbSet<ZoneServiceArea> ZoneServiceAreas => Set<ZoneServiceArea>();

    public DbSet<ZoneAlert> ZoneAlerts => Set<ZoneAlert>();

    public DbSet<ZoneMeterOperation> ZoneMeterOperations => Set<ZoneMeterOperation>();

    public DbSet<ZoneTeamMember> ZoneTeamMembers => Set<ZoneTeamMember>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
