namespace MDMS.Application.Features.Alerts;

public sealed record AlertDto(
    Guid Id,
    string AlertCode,
    Guid ZoneId,
    string ZoneName,
    Guid? MeterId,
    string MeterNo,
    string Type,
    string Message,
    string Severity,
    string Status,
    DateTimeOffset CreatedAt);
