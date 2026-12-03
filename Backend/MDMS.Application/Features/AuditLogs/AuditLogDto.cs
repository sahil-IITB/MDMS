namespace MDMS.Application.Features.AuditLogs;

public sealed record AuditLogDto(
    Guid Id,
    string LogCode,
    DateTimeOffset Timestamp,
    string User,
    string Action,
    string Resource,
    string Status);
