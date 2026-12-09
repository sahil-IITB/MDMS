using MDMS.Application.Features.BulkCommands;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MDMS.Infrastructure.Features.BulkCommands;

public sealed class BulkCommandService(
    ApplicationDbContext db, IMeterCommandPublisher publisher,
    TimeProvider clock, ILogger<BulkCommandService> logger, IConfiguration configuration)
{
    public IQueryable<Meter> EligibleMeters(Guid userId, bool enterprise) =>
        ScopedMeters(userId, enterprise).Where(meter => meter.IsActive &&
            db.Zones.Any(zone => zone.Id == meter.ZoneId && zone.Status == ZoneStatus.Active));

    private IQueryable<Meter> ScopedMeters(Guid userId, bool enterprise)
    {
        if (enterprise) return db.Meters;
        return db.Meters.Where(meter => db.Zones.Any(zone => zone.Id == meter.ZoneId &&
            db.Users.Any(user => user.Id == userId && user.IsActive) &&
            (zone.AdministratorUserId == userId || zone.TeamMembers.Any(member =>
                member.ApplicationUserId == userId && member.Role == "Zone Admin" && member.Status == "Active"))));
    }

    public IQueryable<BulkCommandRequest> Requests(Guid userId, bool enterprise)
    {
        var meters = ScopedMeters(userId, enterprise);
        return enterprise ? db.BulkCommandRequests : db.BulkCommandRequests.Where(request =>
            request.RequestedByUserId == userId &&
            request.Commands.All(command => meters.Any(meter => meter.Id == command.MeterId)));
    }

    public async Task<Guid?> CreateAsync(
        Guid userId, bool enterprise, BulkCommandInput input, CancellationToken cancellationToken)
    {
        var type = input.Type switch
        {
            nameof(BulkMeterCommandType.PingMeter) => BulkMeterCommandType.PingMeter,
            nameof(BulkMeterCommandType.RequestLatestReading) => BulkMeterCommandType.RequestLatestReading,
            _ => (BulkMeterCommandType?)null
        };
        if (type is null || input.MeterIds is not { Length: >= 1 and <= 100 }
            || input.MeterIds.Distinct().Count() != input.MeterIds.Length) return null;

        var allowed = await EligibleMeters(userId, enterprise).CountAsync(
            meter => input.MeterIds.Contains(meter.Id), cancellationToken);
        if (allowed != input.MeterIds.Length) return null;

        var request = new BulkCommandRequest
        {
            Id = Guid.NewGuid(),
            RequestedByUserId = userId,
            Type = type.Value,
            CreatedAt = clock.GetUtcNow(),
            Commands = input.MeterIds.Select(id => new MeterCommand { Id = Guid.NewGuid(), MeterId = id }).ToList()
        };
        var useBroker = !string.IsNullOrWhiteSpace(configuration["RabbitMq:Uri"]);
        if (!useBroker)
        {
            // These commands use the same simulation and stored readings as the worker.
            await MeterCommandExecution.CompleteAsync(db, request.Commands, request.Type, clock.GetUtcNow(),
                failure: null, cancellationToken);
        }

        db.BulkCommandRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);

        if (!useBroker) return request.Id;

        // Finish dispatching a committed request even if the browser disconnects.
        using var dispatchTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        foreach (var command in request.Commands)
        {
            var status = MeterCommandStatus.Queued;
            string? error = null;
            try
            {
                await publisher.PublishAsync(command.Id, dispatchTimeout.Token);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Could not publish meter command {CommandId}.", command.Id);
                status = MeterCommandStatus.Failed;
                error = "The message broker did not confirm the command.";
            }

            // The worker may have completed before the publish confirmation arrived.
            var completedAt = error is null ? (DateTimeOffset?)null : clock.GetUtcNow();
            await db.MeterCommands.Where(item => item.Id == command.Id && item.Status == MeterCommandStatus.Pending)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.Status, status)
                    .SetProperty(item => item.Result, error)
                    .SetProperty(item => item.CompletedAt, completedAt), CancellationToken.None);
        }

        return request.Id;
    }

    public static BulkCommandSummary Summarize(BulkCommandRequest request)
    {
        var commands = request.Commands;
        var succeeded = commands.Count(command => command.Status == MeterCommandStatus.Succeeded);
        var failed = commands.Count(command => command.Status == MeterCommandStatus.Failed);
        var status = succeeded + failed == commands.Count
            ? failed == 0 ? "Succeeded" : "Failed"
            : commands.Any(command => command.Status == MeterCommandStatus.Processing) || succeeded + failed > 0
                ? "Processing"
                : commands.Any(command => command.Status == MeterCommandStatus.Queued) ? "Queued" : "Pending";
        return new(request.Id, request.Type.ToString(), request.CreatedAt, status, commands.Count, succeeded, failed);
    }
}
