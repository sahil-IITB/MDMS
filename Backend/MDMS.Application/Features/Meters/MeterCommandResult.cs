namespace MDMS.Application.Features.Meters;

public sealed record MeterCommandResult(
    MeterDto? Meter,
    MeterCommandError? Error);
