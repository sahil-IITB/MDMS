namespace MDMS.Application.Features.Zones;

public sealed record ZoneMutationDto(
    string Name,
    Guid AdminId,
    string Location,
    string Pincode,
    string Description,
    double? Latitude = null,
    double? Longitude = null,
    string? AdminName = null,
    string? AdminEmail = null);
