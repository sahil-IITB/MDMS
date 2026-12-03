namespace MDMS.Application.Features.Meters;

public sealed record MeterDto(
    Guid Id,
    string MeterNo,
    Guid OwnerId,
    string OwnerName,
    Guid? ZoneId,
    string? ZoneName,
    string Status,
    string? Address,
    DateOnly? InstalledOn,
    string? Tariff,
    DateTimeOffset? LastReading,
    decimal? LastReadingKwh);
