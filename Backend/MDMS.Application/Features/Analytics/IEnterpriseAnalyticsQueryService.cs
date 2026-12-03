namespace MDMS.Application.Features.Analytics;

public interface IEnterpriseAnalyticsQueryService
{
    Task<EnterpriseDashboardDto> GetDashboardAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ZoneConsumptionAverageDto>> GetZoneAveragesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ZoneConsumptionComparisonDto>> GetZoneComparisonAsync(
        EnterpriseReportPeriod period,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserStatusYearDto>> GetUserStatusByYearAsync(
        CancellationToken cancellationToken = default);
}
