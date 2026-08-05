using System.Text;
using System.Text.Json;
using Medora.Application.Interfaces.Services.Communication;
using RabbitMQ.Client;

namespace Medora.Infrastructure.Communication;

public class RabbitMqPublisher(IConnection rabbitMqConnection) : IMessageBus
{
    public async Task PublishAsync<T>(string queueName, T message)
    {
        await using var channel = await rabbitMqConnection.CreateChannelAsync();

        await channel.QueueDeclareAsync(queue: queueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        await channel.BasicPublishAsync(
            exchange: string.Empty, 
            routingKey: queueName, 
            body: body);
    }
}