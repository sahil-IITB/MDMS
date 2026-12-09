using System.Security.Claims;
using System.Security.Cryptography;
using MDMS.Domain.Enums;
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
    private const string ReceiptType = "Admin activity read";

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetLatest(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var activity = GetActivity(userId);
        var unread = await activity.CountAsync(item => !item.IsRead, cancellationToken);
        var latest = await activity.OrderByDescending(item => item.CreatedAt).ThenBy(item => item.Id)
            .Take(8).ToArrayAsync(cancellationToken);

        return Ok(new { unread, latest });
    }

    [HttpPut("{id:guid}/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!await GetActivity(userId).AnyAsync(item => item.Id == id, cancellationToken)) return NotFound();

        await SaveReceiptsAsync(userId, [id], cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var unread = await GetActivity(userId).Where(item => !item.IsRead)
            .Select(item => item.Id).ToArrayAsync(cancellationToken);
        await SaveReceiptsAsync(userId, unread, cancellationToken);
        return NoContent();
    }

    private IQueryable<Activity> GetActivity(Guid userId)
    {
        var receipts = db.Notifications.Where(item => item.UserId == userId && item.Type == ReceiptType);
        if (User.IsInRole("Enterprise Admin"))
        {
            var alerts = db.Alerts.Select(item => new Activity
            {
                Id = item.Id, Title = item.Type, Message = item.Message, CreatedAt = item.CreatedAt,
                IsRead = item.Status != AlertStatus.Open || receipts.Any(receipt => receipt.Message == item.Id.ToString()),
                Source = "alert"
            });
            var logs = db.AuditLogs.Select(item => new Activity
            {
                Id = item.Id, Title = item.Action, Message = item.Resource, CreatedAt = item.Timestamp,
                IsRead = receipts.Any(receipt => receipt.Message == item.Id.ToString()),
                Source = "audit"
            });
            return alerts.Concat(logs);
        }

        var zones = db.Zones.Where(zone =>
            db.Users.Any(user => user.Id == userId && user.IsActive) &&
            (zone.AdministratorUserId == userId || zone.TeamMembers.Any(member =>
                member.ApplicationUserId == userId && member.Role == "Zone Admin" && member.Status == "Active")));
        return db.ZoneAlerts.Where(item => zones.Any(zone => zone.Id == item.ZoneId))
            .Select(item => new Activity
            {
                Id = item.Id, Title = item.Title, Message = item.Detail, CreatedAt = item.CreatedAt,
                IsRead = item.Status != "Open" || receipts.Any(receipt => receipt.Message == item.Id.ToString()),
                Source = "alert"
            });
    }

    private async Task SaveReceiptsAsync(Guid userId, Guid[] sourceIds, CancellationToken cancellationToken)
    {
        if (sourceIds.Length == 0) return;
        var receiptIds = sourceIds.Select(id => ReceiptId(userId, id)).ToArray();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "Notifications" ("Id", "UserId", "Type", "Message", "IsRead")
            SELECT receipt_id, {userId}, {ReceiptType}, source_id::text, TRUE
            FROM unnest({receiptIds}, {sourceIds}) AS items(receipt_id, source_id)
            ON CONFLICT ("Id") DO NOTHING
            """, cancellationToken);
    }

    private static Guid ReceiptId(Guid userId, Guid sourceId)
    {
        Span<byte> key = stackalloc byte[32];
        userId.TryWriteBytes(key);
        sourceId.TryWriteBytes(key[16..]);
        return new Guid(SHA256.HashData(key).AsSpan(0, 16));
    }

    private bool TryGetUserId(out Guid id) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out id);

    private sealed class Activity
    {
        public Guid Id { get; init; }
        public required string Title { get; init; }
        public required string Message { get; init; }
        public DateTimeOffset CreatedAt { get; init; }
        public bool IsRead { get; init; }
        public required string Source { get; init; }
    }
}
