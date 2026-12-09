using System.Security.Claims;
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
        var alerts = db.ConsumptionAlerts.AsNoTracking();
        if (!User.IsInRole("Enterprise Admin"))
        {
            alerts = User.IsInRole("Zone Admin")
                ? alerts.Where(alert => db.Zones.Any(zone => zone.Id == alert.ZoneId &&
                    db.Users.Any(user => user.Id == userId && user.IsActive) &&
                    (zone.AdministratorUserId == userId || zone.TeamMembers.Any(member =>
                        member.ApplicationUserId == userId && member.Role == "Zone Admin" && member.Status == "Active"))))
                : alerts.Where(alert => db.CustomerAccounts.Any(account =>
                    account.Id == alert.CustomerAccountId && account.ApplicationUserId == userId && account.IsActive));
        }

        const int pageSize = 20;
        var items = await alerts.OrderByDescending(alert => alert.CreatedAt).ThenBy(alert => alert.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(alert => new
            {
                alert.Id, alert.MeterNumber, alert.ConsumptionKwh, alert.ThresholdKwh, alert.Period, alert.CreatedAt,
                Status = db.Alerts.Where(item => item.Id == alert.Id).Select(item => item.Status.ToString()).FirstOrDefault() ?? "Open"
            }).ToListAsync(cancellationToken);
        return Ok(new { items, totalPages = (int)Math.Ceiling(await alerts.CountAsync(cancellationToken) / (double)pageSize) });
    }
}
