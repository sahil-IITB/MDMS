namespace MDMS.Application.Features.Meters;

public interface IMeterCommandService
{
    Task<MeterCommandResult> CreateAsync(
        MeterMutationDto mutation,
        Guid actorId,
        CancellationToken cancellationToken = default);

    Task<MeterCommandResult> UpdateAsync(
        Guid meterId,
        MeterUpdateDto mutation,
        Guid actorId,
        CancellationToken cancellationToken = default);
}
