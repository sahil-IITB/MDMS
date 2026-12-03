namespace MDMS.Application.Features.Analytics;

public sealed record EnterpriseDashboardDto(
    int TotalZones,
    int TotalMeters,
    int OpenCriticalAlertCount,
    IReadOnlyList<DashboardCriticalAlertDto> RecentCriticalAlerts);

public sealed record DashboardCriticalAlertDto(
    Guid Id,
    string AlertCode,
    string Type,
    string ZoneName,
    string MeterNo,
    string Severity);
