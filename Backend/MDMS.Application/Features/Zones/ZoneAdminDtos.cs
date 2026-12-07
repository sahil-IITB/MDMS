namespace MDMS.Application.Features.Zones;

public sealed record ZoneProfileDto(
    string Id,
    string Name,
    string Code,
    string Region,
    string Administrator,
    IReadOnlyList<string> ServiceAreas,
    string SyncInterval,
    string AlertThreshold,
    bool EmailAlerts,
    bool SmsAlerts,
    bool WeeklyReport,
    string MaintenanceWindow);

public sealed record ZoneSettingsUpdateRequest(
    string SyncInterval,
    int AlertThreshold,
    bool EmailAlerts,
    bool SmsAlerts,
    bool WeeklyReport,
    string MaintenanceWindow);

public sealed record ZoneSettingsDefaultsDto(
    string Id,
    string SyncInterval,
    string AlertThreshold,
    bool EmailAlerts,
    bool SmsAlerts,
    bool WeeklyReport,
    string MaintenanceWindow);

public sealed record ZoneDashboardDto(
    string Id,
    int TotalMeters,
    int OnlineMeters,
    int OfflineMeters,
    int MaintenanceMeters,
    int RegisteredConsumers,
    int ActiveServiceAreas,
    decimal MonthlyEnergyMwh,
    decimal YearlyEnergyMwh,
    decimal WeeklyEnergyMwh,
    decimal AverageDailyUsageKwh,
    decimal PeakDemandKw,
    decimal CollectionRate,
    decimal OnlineRate,
    string LastFleetSync,
    int MetersNeedingReview,
    string HighestCoverageArea,
    decimal HighestCoveragePercent,
    decimal AverageUsageChangePercent,
    decimal CollectionRateChangePercent);

public sealed record ZoneConsumptionPointDto(string Label, decimal Usage, decimal Previous);

public sealed record ZoneAreaUsageDto(string Id, string Area, decimal Usage);

public sealed record ZoneReportDto(string Id, string Title, string Detail, string UpdatedAt, string Kind);

public sealed record ZoneMeterDto(
    string Id,
    string MeterNumber,
    string Customer,
    string Email,
    string Address,
    string MeterType,
    string Status,
    decimal LastReading,
    string LastSync,
    decimal MonthlyUsage,
    string InstalledOn,
    string TariffPlan);

public sealed record ZoneMeterCreateRequest(
    string MeterNumber,
    string Customer,
    string Email,
    string Address,
    string MeterType,
    string TariffPlan);

public sealed record ZoneMeterReadingDto(
    string Id,
    string MeterId,
    string Day,
    decimal Reading,
    decimal Consumption,
    string Signal);

public sealed record ZoneMeterOperationDto(
    string Id,
    string MeterId,
    string Type,
    string Status,
    string CreatedAt);

public sealed record ZoneUserDto(
    string Id,
    string Name,
    string Email,
    string Phone,
    string Role,
    string Status,
    string LastActive,
    string JoinedOn);

/// <summary>Represents a consumer account assigned to a zone.</summary>
public sealed record ZoneConsumerDto(
    string Id,
    string Name,
    string Email,
    string Phone,
    string Status,
    int MeterCount);

public sealed record ZoneUserInviteRequest(
    string Name,
    string Email,
    string Phone,
    string Role);

public sealed record ZoneUserStatusRequest(string Status);

public sealed record ZoneAlertDto(
    string Id,
    string Title,
    string Detail,
    string MeterNumber,
    string Location,
    string Severity,
    string Status,
    string CreatedAt);

public sealed record ZoneAlertStatusRequest(string Status);

public sealed record ZoneTariffPlanDto(string Id, string Name);


public sealed record ZoneConsumerCreateResult(ZoneConsumerDto Consumer, bool CredentialsSent);

public sealed record ZoneMeterConsumptionReportRow(string MeterNumber, int Readings, decimal ConsumptionKwh);

public sealed record ZoneTableQuery(
    int Page, int PageSize, string? Search, string? Status, string? Type, string? Sort, bool Descending);

public sealed record ZoneTablePage<T>(
    IReadOnlyList<T> Items, int Total, int Page, IReadOnlyDictionary<string, int> Counts);
