namespace MDMS.Application.Features.Zones;

public sealed record ZoneCommandResult(
    ZoneDto? Zone,
    ZoneCommandError? Error);
