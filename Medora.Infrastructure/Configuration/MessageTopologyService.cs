using Medora.Application.Interfaces.Data;
using Medora.Application.Messages;
using RabbitMQ.Client;

namespace Medora.Infrastructure.Configuration;

public class MessageTopologyService(IConnection connection) : IMessageTopologyService
{
    private const int RetryDelayMs = 60_000;

    private static readonly string VerificationQueue = QueueNames.VerificationExpired;
    
    private static readonly string VerificationRetry = $"{VerificationQueue}.retry";
    private static readonly string VerificationDlx   = $"{VerificationQueue}.dlx";
    private static readonly string VerificationDlq   = $"{VerificationQueue}.dlq";

    public async Task DeclareQueuesAsync(CancellationToken ct)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
        
        await DeclareVerificationQueueAsync(channel, ct);
        await DeclareWithDlqAsync(channel, QueueNames.Email, ct: ct);
    }
    
    private static async Task DeclareWithDlqAsync(
        IChannel channel,
        string queue,
        int? retryDelayMs = null,
        CancellationToken ct = default)
    {
        var dlx = $"{queue}.dlx";
        var dlq = $"{queue}.dlq";

        await channel.ExchangeDeclareAsync(dlx, ExchangeType.Direct, durable: true, cancellationToken: ct);

        await channel.QueueDeclareAsync(dlq, durable: true, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: ct);

        await channel.QueueBindAsync(dlq, dlx, routingKey: dlq, cancellationToken: ct);

        if (retryDelayMs is not null)
        {
            await channel.QueueDeclareAsync($"{queue}.retry", durable: true, exclusive: false, autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-message-ttl"] = retryDelayMs.Value,
                    ["x-dead-letter-exchange"] = string.Empty,
                    ["x-dead-letter-routing-key"] = queue
                }, cancellationToken: ct);
        }

        await channel.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = dlx,
                ["x-dead-letter-routing-key"] = dlq
            }, cancellationToken: ct);
    }

    private static async Task DeclareVerificationQueueAsync(IChannel channel, CancellationToken ct)
    {
        await channel.ExchangeDeclareAsync(VerificationDlx, ExchangeType.Direct, durable: true, cancellationToken: ct);

        await channel.QueueDeclareAsync(VerificationDlq, durable: true, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: ct);

        await channel.QueueBindAsync(VerificationDlq, VerificationDlx, routingKey: VerificationDlq, cancellationToken: ct);
        
        await channel.QueueDeclareAsync(VerificationRetry, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-message-ttl"] = RetryDelayMs,
                ["x-dead-letter-exchange"] = string.Empty,
                ["x-dead-letter-routing-key"] = VerificationQueue
            }, cancellationToken: ct);

 
        await channel.QueueDeclareAsync(VerificationQueue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = VerificationDlx,
                ["x-dead-letter-routing-key"] = VerificationDlq
            }, cancellationToken: ct);
    }
}