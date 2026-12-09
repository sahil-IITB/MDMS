using System.Globalization;
using System.Text.Json;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Features.BulkCommands;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace MDMS.Worker;

public sealed class MeterCommandWorker(
    MeterCommandQueue queue, IServiceScopeFactory scopeFactory, TimeProvider clock,
    ILogger<MeterCommandWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await queue.ConnectAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
                await MeterCommandQueue.DeclareAsync(channel, stoppingToken);
                await channel.BasicQosAsync(0, 1, false, stoppingToken);
                var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                channel.ChannelShutdownAsync += (_, _) => { disconnected.TrySetResult(); return Task.CompletedTask; };
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += (_, delivery) => ConsumeAsync(channel, delivery, stoppingToken);
                await channel.BasicConsumeAsync(MeterCommandQueue.Queue, autoAck: false, consumer, stoppingToken);
                await disconnected.Task.WaitAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Meter command consumer disconnected.");
            }

            if (!stoppingToken.IsCancellationRequested) await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }

    private async Task ConsumeAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken cancellationToken)
    {
        Guid commandId;
        try
        {
            commandId = JsonSerializer.Deserialize<Guid>(delivery.Body.Span);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Discarding an invalid meter command message.");
            await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, cancellationToken);
            return;
        }

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                await ProcessAsync(commandId, failure: null, cancellationToken);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken);
                return;
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Meter command {CommandId} attempt {Attempt} failed.", commandId, attempt);
                if (attempt < 3) await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), cancellationToken);
            }
        }

        try
        {
            await ProcessAsync(commandId, "Processing failed after three attempts.", cancellationToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Could not persist a final state for command {CommandId}.", commandId);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true, cancellationToken);
        }
    }

    private async Task ProcessAsync(Guid id, string? failure, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.MeterCommands.Where(command => command.Id == id &&
                (command.Status == MeterCommandStatus.Pending || command.Status == MeterCommandStatus.Queued))
            .ExecuteUpdateAsync(update => update.SetProperty(command => command.Status, MeterCommandStatus.Processing), cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        // Lock the command row until its terminal result commits. A redelivery then sees that result.
        var rows = await db.MeterCommands.FromSqlInterpolated(
            $"""SELECT * FROM "MeterCommands" WHERE "Id" = {id} FOR UPDATE""").ToListAsync(cancellationToken);
        var command = rows.SingleOrDefault();
        if (command is null || command.Status is MeterCommandStatus.Succeeded or MeterCommandStatus.Failed) return;

        var meter = await db.Meters.FindAsync([command.MeterId], cancellationToken);
        var request = await db.BulkCommandRequests.FindAsync([command.BulkCommandRequestId], cancellationToken);
        var result = failure is not null || meter?.IsActive != true
            ? null
            : request!.Type == BulkMeterCommandType.PingMeter
                ? "Meter responded to simulated ping."
                : await GetLatestReadingAsync(db, meter.Id, cancellationToken);
        command.Status = result is null ? MeterCommandStatus.Failed : MeterCommandStatus.Succeeded;
        command.Result = result ?? failure ?? (meter?.IsActive != true ? "Meter is inactive." : "No reading is available.");
        command.CompletedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Meter command {CommandId} finished with {Status}.", command.Id, command.Status);
    }

    private static async Task<string?> GetLatestReadingAsync(
        ApplicationDbContext db, Guid meterId, CancellationToken cancellationToken)
    {
        var reading = await db.MeterReadings.Where(item => item.MeterId == meterId)
            .OrderByDescending(item => item.RecordedAt).ThenByDescending(item => item.Id)
            .Select(item => new { item.ReadingKwh, item.RecordedAt }).FirstOrDefaultAsync(cancellationToken);
        return reading is null ? null : string.Create(CultureInfo.InvariantCulture,
            $"{reading.ReadingKwh:0.##} kWh at {reading.RecordedAt:u}");
    }
}
