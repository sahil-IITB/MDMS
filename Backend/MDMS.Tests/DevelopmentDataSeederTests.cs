using MDMS.API.Development;
using Xunit;

namespace MDMS.Tests;

public sealed class DevelopmentDataSeederTests
{
    [Fact]
    public void CreatePlanIncludesSmallCredentialReadyAccountsAndLinkedDemoData()
    {
        var plan = DevelopmentDataSeeder.CreatePlan();

        Assert.Equal(11, plan.Users.Count);
        Assert.Equal(2, plan.Users.Count(user => user.Role == "Enterprise Admin"));
        Assert.Equal(3, plan.Users.Count(user => user.Role == "Zone Admin"));
        Assert.Equal(6, plan.Users.Count(user => user.Role == "End-user"));
        Assert.Equal(3, plan.Zones.Count);
        Assert.Equal(6, plan.ZoneServiceAreas.Count);
        Assert.Equal(3, plan.ZoneTeamMembers.Count);
        Assert.Equal(6, plan.ZoneAlerts.Count);
        Assert.Equal(6, plan.CustomerAccounts.Count);
        Assert.Equal(12, plan.Meters.Count);
        Assert.Equal(72, plan.Bills.Count);
        Assert.Equal(60, plan.Payments.Count);
        Assert.Equal(6, plan.Notifications.Count);
        Assert.Equal(12, plan.EndUserNotifications.Count);
        Assert.All(
            plan.Users.Where(user => user.Role == "Zone Admin"),
            admin => Assert.Contains(
                plan.Zones,
                zone => zone.Id == admin.ZoneId && zone.AssignedAdminId == admin.Id));
        Assert.All(
            plan.Users.Where(user => user.Role == "Zone Admin"),
            admin => Assert.Contains(
                plan.ZoneTeamMembers,
                member => member.ApplicationUserId == admin.Id &&
                          member.ZoneId == admin.ZoneId &&
                          member.Status == "Active"));
        Assert.All(
            plan.CustomerAccounts,
            account => Assert.Contains(
                plan.Users,
                user => user.Id == account.ApplicationUserId && user.Role == "End-user"));
        Assert.All(
            plan.Meters,
            meter => Assert.Contains(
                plan.CustomerAccounts,
                account => account.Id == meter.CustomerAccountId &&
                           account.ZoneId == meter.ZoneId));
        Assert.All(
            plan.Payments,
            payment => Assert.Contains(
                plan.Bills,
                bill => bill.Id == payment.BillId &&
                        bill.Status == MDMS.Domain.Enums.BillStatus.Paid &&
                        bill.Amount == payment.Amount));
        Assert.All(
            plan.EndUserNotifications,
            notification => Assert.Contains(
                plan.CustomerAccounts,
                account => account.Id == notification.CustomerAccountId));
    }
}
