using System.Security.Claims;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MDMS.API.Controllers.Notifications;

[ApiController]
[Authorize(Roles = "Zone Admin,Enterprise Admin")]
[Route("api/admin/notifications")]
public sealed class AdminNotificationsController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetLatest(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var notifications = db.Notifications.AsNoTracking().Where(item => item.UserId == userId);
        var unread = await notifications.CountAsync(item => !item.IsRead, cancellationToken);
        var latest = await notifications.OrderByDescending(item => item.CreatedAt).ThenBy(item => item.Id)
            .Take(8).Select(item => new
            {
                item.Id,
                Title = item.Type,
                item.Message,
                item.IsRead
            }).ToArrayAsync(cancellationToken);

        return Ok(new { unread, latest });
    }

    [HttpPut("{id:guid}/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var updated = await db.Notifications.Where(item => item.UserId == userId && item.Id == id)
            .ExecuteUpdateAsync(change => change.SetProperty(item => item.IsRead, true), cancellationToken);
        return updated == 0 ? NotFound() : NoContent();
    }

    [HttpPost("read-all")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        await db.Notifications.Where(item => item.UserId == userId && !item.IsRead)
            .ExecuteUpdateAsync(change => change.SetProperty(item => item.IsRead, true), cancellationToken);
        return NoContent();
    }

    private bool TryGetUserId(out Guid id) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out id);
}
