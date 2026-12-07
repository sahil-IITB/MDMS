namespace MDMS.Application.Features.Analytics;

public interface IEnterpriseAnalyticsQueryService
{
    Task<IReadOnlyList<ZoneMapPointDto>> GetZoneMapAsync(CancellationToken cancellationToken = default);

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


public sealed record ZoneMapPointDto(
    Guid Id, string Name, double? Latitude, double? Longitude, int Users, decimal MonthKwh, int CriticalAlerts);
