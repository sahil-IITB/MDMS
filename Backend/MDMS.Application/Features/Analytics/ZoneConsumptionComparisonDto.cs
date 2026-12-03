namespace MDMS.Application.Features.Analytics;

public sealed record ZoneConsumptionComparisonDto(
    int Id,
    string Period,
    string Label,
    IReadOnlyDictionary<string, decimal> ZoneTotals);
