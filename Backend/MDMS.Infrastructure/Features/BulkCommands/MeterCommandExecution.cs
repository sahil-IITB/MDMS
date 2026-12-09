using System.Globalization;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Features.BulkCommands;

public static class MeterCommandExecution
{
    public static async Task CompleteAsync(
        ApplicationDbContext db, IReadOnlyList<MeterCommand> commands, BulkMeterCommandType type,
        DateTimeOffset completedAt, string? failure, CancellationToken cancellationToken)
    {
        var meterIds = commands.Select(command => command.MeterId).Distinct().ToArray();
        var activeMeters = db.Meters.Where(meter => meterIds.Contains(meter.Id) && meter.IsActive);
        var results = new Dictionary<Guid, string?>();
        if (failure is null && type == BulkMeterCommandType.PingMeter)
        {
            var activeIds = await activeMeters.Select(meter => meter.Id).ToListAsync(cancellationToken);
            results = activeIds.ToDictionary(id => id, _ => (string?)"Meter responded to simulated ping.");
        }
        else if (failure is null)
        {
            var readings = await activeMeters.Select(meter => new
            {
                meter.Id,
                Latest = meter.Readings.OrderByDescending(reading => reading.RecordedAt).ThenByDescending(reading => reading.Id)
                    .Select(reading => new { reading.ReadingKwh, reading.RecordedAt }).FirstOrDefault()
            }).ToListAsync(cancellationToken);
            results = readings.ToDictionary(meter => meter.Id, meter => meter.Latest is { } reading
                ? string.Create(CultureInfo.InvariantCulture, $"{reading.ReadingKwh:0.##} kWh at {reading.RecordedAt:u}")
                : null);
        }

        foreach (var command in commands)
        {
            var active = results.TryGetValue(command.MeterId, out var result);
            command.Status = result is null ? MeterCommandStatus.Failed : MeterCommandStatus.Succeeded;
            command.Result = result ?? failure ?? (active ? "No reading is available." : "Meter is inactive.");
            command.CompletedAt = completedAt;
        }
    }
}
