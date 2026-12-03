namespace MDMS.Application.Features.Zones;

public sealed record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int Total);
