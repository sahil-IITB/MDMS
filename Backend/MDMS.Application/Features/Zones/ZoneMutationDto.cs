namespace MDMS.Application.Features.Zones;

public sealed record ZoneMutationDto(
    string Name,
    Guid AdminId,
    string Location,
    string Pincode,
    string Description);
