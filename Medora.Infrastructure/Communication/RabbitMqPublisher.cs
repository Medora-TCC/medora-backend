using System.Text.Json;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using RabbitMQ.Client;

namespace Medora.Infrastructure.Communication;

public class RabbitMqPublisher(IConnection rabbitMqConnection) : IMessageBus
{
    public Task PublishAsync<T>(string queueName, T message, CancellationToken ct = default)
        => PublishBatchAsync(queueName, [message], ct);

    public async Task PublishBatchAsync<T>(string queueName, IEnumerable<T> messages, CancellationToken ct = default)
    {
        if (!messages.Any()) return;
        
        await using var channel = await rabbitMqConnection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            ct);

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
                routingKey: QueueNames.Email,
                mandatory: true,
                basicProperties: props,
                body: body,
                cancellationToken: ct);
        }
    }
}