using MDMS.Application.Features.Zones;

namespace MDMS.Application.Features.Meters;

public interface IMeterQueryService
{
    Task<PagedResultDto<MeterDto>> GetMetersAsync(
        MeterListQuery query,
        CancellationToken cancellationToken = default);
}
