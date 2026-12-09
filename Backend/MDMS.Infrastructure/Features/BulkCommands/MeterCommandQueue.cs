using System.Text.Json;
using MDMS.Application.Features.BulkCommands;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

namespace MDMS.Infrastructure.Features.BulkCommands;

public sealed class MeterCommandQueue(IConfiguration configuration) : IMeterCommandPublisher, IAsyncDisposable
{
    private readonly SemaphoreSlim publisherLock = new(1);
    private IConnection? publisherConnection;
    private IChannel? publisherChannel;
    public const string Exchange = "mdms.meter-commands";
    public const string Queue = "mdms.meter-commands.worker";
    public const string RoutingKey = "meter.command";

    public Task<IConnection> ConnectAsync(CancellationToken cancellationToken)
    {
        var url = configuration["RabbitMq:Uri"] ?? throw new InvalidOperationException("RabbitMq:Uri is required.");
        return new ConnectionFactory
        {
            Uri = new Uri(url),
            AutomaticRecoveryEnabled = false,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        }.CreateConnectionAsync(cancellationToken);
    }

    public static async Task DeclareAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Direct, durable: true, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-queue-type"] = "quorum", ["x-delivery-limit"] = 5 },
            cancellationToken: cancellationToken);
        await channel.QueueBindAsync(Queue, Exchange, RoutingKey, cancellationToken: cancellationToken);
    }

    public async Task PublishAsync(Guid commandId, CancellationToken cancellationToken)
    {
        await publisherLock.WaitAsync(cancellationToken);
        try
        {
            if (publisherChannel?.IsOpen != true)
            {
                if (publisherChannel is not null) await publisherChannel.DisposeAsync();
                if (publisherConnection is not null) await publisherConnection.DisposeAsync();
                publisherConnection = await ConnectAsync(cancellationToken);
                publisherChannel = await publisherConnection.CreateChannelAsync(
                    new CreateChannelOptions(true, true), cancellationToken);
                await DeclareAsync(publisherChannel, cancellationToken);
            }

            await publisherChannel.BasicPublishAsync(Exchange, RoutingKey, mandatory: true,
                new BasicProperties { Persistent = true, ContentType = "application/json" },
                JsonSerializer.SerializeToUtf8Bytes(commandId), cancellationToken);
        }
        finally
        {
            publisherLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (publisherChannel is not null) await publisherChannel.DisposeAsync();
        if (publisherConnection is not null) await publisherConnection.DisposeAsync();
        publisherLock.Dispose();
    }
}
