using MDMS.Domain.Entities;
using MDMS.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Persistence;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();

    public DbSet<Meter> Meters => Set<Meter>();

    public DbSet<MeterReading> MeterReadings => Set<MeterReading>();

    public DbSet<Bill> Bills => Set<Bill>();

    public DbSet<BillDailyReading> BillDailyReadings => Set<BillDailyReading>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<EndUserNotification> EndUserNotifications => Set<EndUserNotification>();

    public DbSet<Zone> Zones => Set<Zone>();

    public DbSet<ZoneServiceArea> ZoneServiceAreas => Set<ZoneServiceArea>();

    public DbSet<ZoneAlert> ZoneAlerts => Set<ZoneAlert>();

    public DbSet<ZoneMeterOperation> ZoneMeterOperations => Set<ZoneMeterOperation>();

    public DbSet<ZoneTeamMember> ZoneTeamMembers => Set<ZoneTeamMember>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
