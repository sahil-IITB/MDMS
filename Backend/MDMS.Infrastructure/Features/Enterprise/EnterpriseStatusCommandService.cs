using MDMS.Application.Features.Enterprise;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Enterprise;

public sealed class EnterpriseStatusCommandService(ApplicationDbContext db)
    : IEnterpriseStatusCommandService
{
    public async Task<bool> UpdateMeterStatusAsync(
        Guid meterId,
        MeterStatus status,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        if (status is not (MeterStatus.Active or MeterStatus.Deactivated))
        {
            throw new ArgumentOutOfRangeException(
                nameof(status),
                "Only Active and Deactivated meter statuses can be set.");
        }

        var meter = await db.Meters.SingleOrDefaultAsync(
            item => item.Id == meterId,
            cancellationToken);
        if (meter is null)
        {
            return false;
        }

        if (meter.Status == status)
        {
            return true;
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);
        meter.Status = status;
        meter.IsActive = status == MeterStatus.Active;
        db.AuditLogs.Add(await CreateAuditLogAsync(
            actorId,
            "Changed meter status",
            LimitResource($"{meter.MeterNumber} ({status})"),
            cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateUserStatusAsync(
        Guid userId,
        bool isActive,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users.SingleOrDefaultAsync(
            item => item.Id == userId,
            cancellationToken);
        if (user is null)
        {
            return false;
        }

        if (user.IsActive == isActive)
        {
            return true;
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);
        user.IsActive = isActive;
        user.DeactivatedAt = isActive ? null : DateTimeOffset.UtcNow;
        user.SecurityStamp = Guid.NewGuid().ToString();
        var statusLabel = isActive ? "Active" : "Deactivated";
        db.AuditLogs.Add(await CreateAuditLogAsync(
            actorId,
            "Changed user status",
            LimitResource(
                $"USR-{user.Id.ToString("N")[..8].ToUpperInvariant()} - {user.DisplayName} ({statusLabel})"),
            cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private async Task<AuditLog> CreateAuditLogAsync(
        Guid actorId,
        string action,
        string resource,
        CancellationToken cancellationToken)
    {
        var actorName = await db.Users
            .Where(user => user.Id == actorId)
            .Select(user => user.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);
        if (actorName is null)
        {
            throw new InvalidOperationException(
                "The authenticated status-change actor no longer exists.");
        }

        return new AuditLog
        {
            Id = Guid.NewGuid(),
            LogCode = $"LOG-{Guid.NewGuid():N}",
            Timestamp = DateTimeOffset.UtcNow,
            UserId = actorId,
            UserDisplayName = actorName[..Math.Min(actorName.Length, 150)],
            Action = action,
            Resource = resource,
            Status = AuditLogStatus.Success
        };
    }

    private static string LimitResource(string resource)
    {
        return resource[..Math.Min(resource.Length, 160)];
    }
}
