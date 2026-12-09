namespace MDMS.Domain.Entities;

public enum BulkMeterCommandType { PingMeter, RequestLatestReading }
public enum MeterCommandStatus { Pending, Queued, Processing, Succeeded, Failed }

public sealed class BulkCommandRequest
{
    public Guid Id { get; set; }
    public Guid RequestedByUserId { get; set; }
    public BulkMeterCommandType Type { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<MeterCommand> Commands { get; set; } = [];
}

public sealed class MeterCommand
{
    public Guid Id { get; set; }
    public Guid BulkCommandRequestId { get; set; }
    public BulkCommandRequest Request { get; set; } = null!;
    public Guid MeterId { get; set; }
    public Meter Meter { get; set; } = null!;
    public MeterCommandStatus Status { get; set; }
    public string? Result { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
