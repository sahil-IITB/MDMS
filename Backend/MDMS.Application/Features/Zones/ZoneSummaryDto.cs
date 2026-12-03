namespace MDMS.Application.Features.Zones;

public sealed record ZoneSummaryDto(
    int TotalMeters,
    int ActiveMeters,
    int Consumers,
    int OpenAlerts);
