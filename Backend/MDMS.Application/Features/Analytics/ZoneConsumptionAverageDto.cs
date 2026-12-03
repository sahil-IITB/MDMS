namespace MDMS.Application.Features.Analytics;

public sealed record ZoneConsumptionAverageDto(
    Guid Id,
    Guid ZoneId,
    string Zone,
    decimal AvgKwh,
    decimal TotalKwh);
