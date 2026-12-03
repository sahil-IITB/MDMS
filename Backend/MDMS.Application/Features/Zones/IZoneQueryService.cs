namespace MDMS.Application.Features.Zones;

public interface IZoneQueryService
{
    Task<bool> ZoneExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<ZoneDto>> GetZonesAsync(
        ZoneListQuery query,
        CancellationToken cancellationToken = default);

    Task<ZoneDto?> GetZoneByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ZoneSummaryDto?> GetZoneSummaryAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
