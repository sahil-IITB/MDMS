using System.Security.Claims;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MDMS.API.Controllers.EndUser;

[ApiController]
[Authorize(Roles = "End-user,Zone Admin,Enterprise Admin")]
[Route("api/consumption-alerts")]
public sealed class ConsumptionAlertsController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, CancellationToken cancellationToken = default)
    {
        if (page is < 1 or > 100000) return BadRequest();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Unauthorized();

        var enterprise = User.IsInRole("Enterprise Admin");
        var zoneAdmin = User.IsInRole("Zone Admin");
        var zones = db.Zones.Where(zone =>
            db.Users.Any(user => user.Id == userId && user.IsActive) &&
            (zone.AdministratorUserId == userId || zone.TeamMembers.Any(member =>
                member.ApplicationUserId == userId && member.Role == "Zone Admin" && member.Status == "Active")));
        var accounts = db.CustomerAccounts.Where(account => account.ApplicationUserId == userId && account.IsActive);

        var existingAlerts = db.Alerts.AsNoTracking().Where(alert => alert.Type == "High consumption");
        var billingAlerts = db.ConsumptionAlerts.AsNoTracking();
        if (!enterprise)
        {
            existingAlerts = zoneAdmin
                ? existingAlerts.Where(alert => zones.Any(zone => zone.Id == alert.ZoneId))
                : existingAlerts.Where(alert => db.Meters.Any(meter => meter.Id == alert.MeterId &&
                    accounts.Any(account => account.Id == meter.CustomerAccountId)));
            billingAlerts = zoneAdmin
                ? billingAlerts.Where(alert => zones.Any(zone => zone.Id == alert.ZoneId))
                : billingAlerts.Where(alert => accounts.Any(account => account.Id == alert.CustomerAccountId));
        }

        var existing = existingAlerts.Select(alert => new AlertRow
        {
            Id = alert.Id,
            MeterNumber = db.Meters.Where(meter => meter.Id == alert.MeterId)
                .Select(meter => meter.MeterNumber).FirstOrDefault(),
            ConsumptionKwh = null,
            ThresholdKwh = null,
            Period = null,
            CreatedAt = alert.CreatedAt,
            Status = alert.Status
        });
        var billing = billingAlerts.Select(alert => new AlertRow
        {
            Id = alert.Id,
            MeterNumber = alert.MeterNumber,
            ConsumptionKwh = alert.ConsumptionKwh,
            ThresholdKwh = alert.ThresholdKwh,
            Period = alert.Period,
            CreatedAt = alert.CreatedAt,
            Status = db.Alerts.Where(item => item.Id == alert.Id).Select(item => (AlertStatus?)item.Status)
                .FirstOrDefault() ?? AlertStatus.Open
        });

        // Installations before Phase3Operations can still serve the existing alerts.
        var hasBillingAlerts = await db.Database.SqlQueryRaw<bool>(
            """SELECT to_regclass('"ConsumptionAlerts"') IS NOT NULL AS "Value" """)
            .SingleAsync(cancellationToken);
        if (!hasBillingAlerts)
        {
            return await ReadPageAsync(existing, page, cancellationToken);
        }

        var unmatched = existing.Where(alert => !billingAlerts.Any(item => item.Id == alert.Id));
        return await ReadPageAsync(billing.Concat(unmatched), page, cancellationToken);
    }

    private async Task<IActionResult> ReadPageAsync(
        IQueryable<AlertRow> alerts, int page, CancellationToken cancellationToken)
    {
        const int pageSize = 20;
        var rows = await alerts.OrderByDescending(alert => alert.CreatedAt).ThenBy(alert => alert.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = rows.Select(alert => new
        {
            alert.Id, alert.MeterNumber, alert.ConsumptionKwh, alert.ThresholdKwh, alert.Period, alert.CreatedAt,
            Status = alert.Status.ToString()
        });
        var count = await alerts.CountAsync(cancellationToken);
        return Ok(new { items, totalPages = (int)Math.Ceiling(count / (double)pageSize) });
    }

    private sealed class AlertRow
    {
        public Guid Id { get; init; }
        public string? MeterNumber { get; init; }
        public decimal? ConsumptionKwh { get; init; }
        public decimal? ThresholdKwh { get; init; }
        public DateOnly? Period { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
        public AlertStatus Status { get; init; }
    }
}
