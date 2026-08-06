using System.Text;
using System.Text.Json;
using Medora.Application.Interfaces.Services.Communication;
using RabbitMQ.Client;

namespace Medora.Infrastructure.Communication ;

public class RabbitMqPublisher(IConnection rabbitMqConnection) : IMessageBus
{
    public async Task PublishAsync<T>(string queueName, T message)
    {
        await using var channel = await rabbitMqConnection.CreateChannelAsync();
        
        await QueueConfig(channel);

        await channel.QueueDeclareAsync(queue: queueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        await channel.BasicPublishAsync(
            exchange: string.Empty, 
            routingKey: queueName, 
            body: body);
    }
    
    private async Task QueueConfig(IChannel channel)
    {
        const string emailQueueName = "email_queue";
        const string emailExchangeDlx = "email_dlx";
        const string emailDlq = "email_dlq";

        await channel.ExchangeDeclareAsync(exchange: emailExchangeDlx, type: ExchangeType.Direct, durable: true);

        await channel.QueueDeclareAsync(queue: emailDlq, durable: true, exclusive: false, autoDelete: false,
            arguments: null);
        
        await channel.QueueBindAsync(queue: emailDlq, exchange: emailExchangeDlx, routingKey: emailDlq);

        var arguments = new Dictionary<string, object?>
        {
            { "x-dead-letter-exchange", emailExchangeDlx },
            { "x-dead-letter-routing-key", emailDlq }
        };

        await channel.QueueDeclareAsync(
            queue: emailQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: arguments);
    }
}