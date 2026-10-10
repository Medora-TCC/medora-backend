using System.Collections.Concurrent;
using System.Text.Json;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using RabbitMQ.Client;

namespace Medora.Infrastructure.Communication;

public class RabbitMqPublisher(IConnection rabbitMqConnection) : IMessageBus
{
    private sealed record QueueTopology(string Queue, string Dlx, string Dlq);

    private static readonly Dictionary<string, QueueTopology> Topologies = new()
    {
        [QueueNames.Email] = new("email_queue", "email_dlx", "email_dlq"),
        [QueueNames.VerificationExpired] = new("verification_queue", "verification_dlx", "verification_dlq")
    };

    private static readonly ConcurrentDictionary<string, bool> DeclaredQueues = new();

    public Task PublishAsync<T>(string queueName, T message, CancellationToken ct = default)
        => PublishBatchAsync(queueName, [message], ct);

    public async Task PublishBatchAsync<T>(string queueName, IEnumerable<T> messages, CancellationToken ct = default)
    {
        await using var channel = await rabbitMqConnection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            ct);
        
        await EnsureTopologyAsync(channel, queueName, ct);

        var props = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json"
        };

        foreach (var message in messages)
        {
            var body = JsonSerializer.SerializeToUtf8Bytes(message);

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: queueName,
                mandatory: false,
                basicProperties: props,
                body: body,
                cancellationToken: ct);
        }
    }

    private static async Task EnsureTopologyAsync(IChannel channel, string queueName, CancellationToken ct)
    {
        if (DeclaredQueues.ContainsKey(queueName)) return;

        if (!Topologies.TryGetValue(queueName, out var topology))
            throw new InvalidOperationException($"Fila '{queueName}' sem topologia configurada");

        await channel.ExchangeDeclareAsync(topology.Dlx, ExchangeType.Direct, durable: true, cancellationToken: ct);

        await channel.QueueDeclareAsync(topology.Dlq, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: ct);
        
        await channel.QueueBindAsync(topology.Dlq, topology.Dlx, topology.Dlq, cancellationToken: ct);
        
        var arguments = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = topology.Dlx,
            ["x-dead-letter-routing-key"] = topology.Dlq,
        };

        await channel.QueueDeclareAsync(topology.Queue, durable: true, exclusive: false, autoDelete: false,
            arguments: arguments, cancellationToken: ct);

        DeclaredQueues.TryAdd(queueName, true);
    }
}