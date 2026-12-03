using MDMS.Application.Features.Zones;

namespace MDMS.Application.Features.Alerts;

public interface IAlertQueryService
{
    Task<PagedResultDto<AlertDto>> GetAlertsAsync(
        AlertListQuery query,
        CancellationToken cancellationToken = default);
}
