using MDMS.Application.Features.Alerts;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.Alerts;

public sealed class AlertCommandService(ApplicationDbContext db) : IAlertCommandService
{
    public async Task<AlertCommandResult> UpdateStatusAsync(
        Guid alertId,
        AlertStatus targetStatus,
        Guid actorId,
        CancellationToken cancellationToken = default)
    {
        if (targetStatus is not (AlertStatus.Acknowledged or AlertStatus.Resolved))
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetStatus),
                "Only Acknowledged and Resolved statuses can be set.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);
        var alertCode = await db.Alerts
            .Where(item => item.Id == alertId)
            .Select(item => item.AlertCode)
            .SingleOrDefaultAsync(cancellationToken);
        if (alertCode is null)
        {
            return new AlertCommandResult(AlertCommandError.AlertNotFound);
        }

        var eligibleAlerts = db.Alerts.Where(item => item.Id == alertId);
        eligibleAlerts = targetStatus == AlertStatus.Acknowledged
            ? eligibleAlerts.Where(item => item.Status == AlertStatus.Open)
            : eligibleAlerts.Where(item =>
                item.Status == AlertStatus.Open ||
                item.Status == AlertStatus.Acknowledged);

        var updatedCount = await eligibleAlerts.ExecuteUpdateAsync(
            setters => setters.SetProperty(item => item.Status, targetStatus),
            cancellationToken);
        if (updatedCount == 0)
        {
            return new AlertCommandResult(AlertCommandError.InvalidStatusTransition);
        }

        var actorName = await db.Users
            .Where(user => user.Id == actorId)
            .Select(user => user.DisplayName)
            .SingleOrDefaultAsync(cancellationToken);
        if (actorName is null)
        {
            throw new InvalidOperationException(
                "The authenticated alert-change actor no longer exists.");
        }

        db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            LogCode = $"LOG-{Guid.NewGuid():N}",
            Timestamp = DateTimeOffset.UtcNow,
            UserId = actorId,
            UserDisplayName = actorName[..Math.Min(actorName.Length, 150)],
            Action = targetStatus == AlertStatus.Acknowledged
                ? "Acknowledged alert"
                : "Resolved alert",
            Resource = $"{alertCode} ({targetStatus})",
            Status = AuditLogStatus.Success
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AlertCommandResult(null);
    }
}
