namespace MDMS.Application.Features.Zones;

public sealed record ZoneDto(
    Guid Id,
    string ZoneCode,
    string Name,
    string? Location,
    string? Pincode,
    string? Description,
    Guid? AdminId,
    string? AdminName,
    string Status,
    int TotalMeters,
    double? Latitude = null,
    double? Longitude = null,
    bool? CredentialsSent = null);
