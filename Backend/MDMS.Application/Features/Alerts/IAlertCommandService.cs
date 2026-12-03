using MDMS.Domain.Enums;

namespace MDMS.Application.Features.Alerts;

public interface IAlertCommandService
{
    Task<AlertCommandResult> UpdateStatusAsync(
        Guid alertId,
        AlertStatus status,
        Guid actorId,
        CancellationToken cancellationToken = default);
}
