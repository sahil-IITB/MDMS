using MDMS.Domain.Enums;

namespace MDMS.Application.Features.Enterprise;

public interface IEnterpriseStatusCommandService
{
    Task<bool> UpdateMeterStatusAsync(
        Guid meterId,
        MeterStatus status,
        Guid actorId,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateUserStatusAsync(
        Guid userId,
        bool isActive,
        Guid actorId,
        CancellationToken cancellationToken = default);
}
