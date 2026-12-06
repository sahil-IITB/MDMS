namespace MDMS.Application.Features.Zones;

public interface IZoneAdminService
{
    Task<ZoneProfileDto?> GetProfileAsync(Guid administratorUserId, CancellationToken cancellationToken);

    Task<ZoneProfileDto?> UpdateSettingsAsync(
        Guid administratorUserId,
        ZoneSettingsUpdateRequest request,
        CancellationToken cancellationToken);

    Task<ZoneSettingsDefaultsDto?> GetSettingsDefaultsAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken);

    Task<ZoneDashboardDto?> GetDashboardAsync(Guid administratorUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ZoneMeterDto>?> GetMetersAsync(Guid administratorUserId, CancellationToken cancellationToken);

    Task<ZoneMeterDto?> GetMeterAsync(Guid administratorUserId, Guid meterId, CancellationToken cancellationToken);

    Task<ZoneMeterDto?> CreateMeterAsync(
        Guid administratorUserId,
        ZoneMeterCreateRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ZoneMeterReadingDto>?> GetMeterReadingsAsync(
        Guid administratorUserId,
        Guid? meterId,
        CancellationToken cancellationToken);

    Task<ZoneMeterOperationDto?> RequestMeterSyncAsync(
        Guid administratorUserId,
        Guid meterId,
        CancellationToken cancellationToken);

    Task<ZoneMeterOperationDto?> CreateMeterServiceRequestAsync(
        Guid administratorUserId,
        Guid meterId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ZoneConsumptionPointDto>?> GetConsumptionAsync(
        Guid administratorUserId,
        string period,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ZoneAreaUsageDto>?> GetAreaUsageAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ZoneReportDto>?> GetReportsAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ZoneTariffPlanDto>> GetTariffPlansAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ZoneUserDto>?> GetUsersAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ZoneConsumerDto>?> GetConsumersAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken);

    Task<ZoneUserDto?> InviteUserAsync(
        Guid administratorUserId,
        ZoneUserInviteRequest request,
        CancellationToken cancellationToken);

    Task<ZoneUserDto?> UpdateUserStatusAsync(
        Guid administratorUserId,
        Guid memberId,
        string status,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ZoneAlertDto>?> GetAlertsAsync(
        Guid administratorUserId,
        CancellationToken cancellationToken);

    Task<ZoneAlertDto?> UpdateAlertStatusAsync(
        Guid administratorUserId,
        Guid alertId,
        string status,
        CancellationToken cancellationToken);
}
