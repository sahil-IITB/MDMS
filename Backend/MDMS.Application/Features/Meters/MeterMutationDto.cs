namespace MDMS.Application.Features.Meters;

public sealed record MeterMutationDto(
    string MeterNo,
    Guid OwnerId,
    Guid ZoneId,
    string Address,
    DateOnly InstalledOn,
    string Tariff);
