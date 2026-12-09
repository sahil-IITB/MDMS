namespace MDMS.Application.Features.BulkCommands;

public sealed class BulkCommandInput
{
    public string Type { get; init; } = "";
    public Guid[] MeterIds { get; init; } = [];
}

public sealed record BulkCommandSummary(
    Guid Id, string Type, DateTimeOffset CreatedAt, string Status,
    int Total, int Succeeded, int Failed);

public sealed record MeterCommandResult(
    Guid Id, string MeterNumber, string Status, string? Result, DateTimeOffset? CompletedAt);

public sealed record CommandMeter(Guid Id, string MeterNumber);

public interface IMeterCommandPublisher
{
    Task PublishAsync(Guid commandId, CancellationToken cancellationToken);
}
