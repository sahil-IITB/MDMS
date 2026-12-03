using MDMS.Domain.Enums;

namespace MDMS.Application.Features.Zones;

public interface IZoneCommandService
{
    Task<ZoneCommandResult> CreateAsync(
        ZoneMutationDto mutation,
        Guid actorId,
        CancellationToken cancellationToken = default);

    Task<ZoneCommandResult> UpdateAsync(
        Guid zoneId,
        ZoneMutationDto mutation,
        Guid actorId,
        CancellationToken cancellationToken = default);

    Task<ZoneCommandResult> UpdateStatusAsync(
        Guid zoneId,
        ZoneStatus status,
        Guid actorId,
        CancellationToken cancellationToken = default);
}
