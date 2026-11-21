using Medora.Application.Interfaces.Data;
using Medora.Application.Messages;
using RabbitMQ.Client;

namespace Medora.Infrastructure.Configuration;

public class MessageTopologyService(IConnection connection) : IMessageTopologyService
{
    public const int EmailRetryDelayMs = 30_000;
    private const int EmailDlqTtlMs = 24 * 60 * 60 * 1000;

    public static string RetryQueueOf(string queue) => $"{queue}.retry";

    public async Task DeclareQueuesAsync(CancellationToken ct)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);

        // Sem fila de retry: após um resultado inconclusivo, a nova tentativa é agendada no banco
        // (Doctors.NextVerificationAttemptAt) e reenfileirada pelo job periódico.
        await DeclareWithDlqAsync(channel, QueueNames.VerificationExpired, ct: ct);
        await DeclareWithDlqAsync(channel, QueueNames.DoctorRegistration, ct: ct);

        // Pedidos de execução manual de jobs (vindos do admin). Sem retry: um pedido inválido vai para a DLQ.
        await DeclareWithDlqAsync(channel, QueueNames.JobTrigger, ct: ct);

        await DeclareWithDlqAsync(channel, QueueNames.Email,
            retryDelayMs: EmailRetryDelayMs,
            dlqTtlMs: EmailDlqTtlMs, ct: ct);
    }

    private static async Task DeclareWithDlqAsync(
        IChannel channel, string queue,
        int? retryDelayMs = null,
        int? dlqTtlMs = null, CancellationToken ct = default)
    {
        var dlx = $"{queue}.dlx";
        var dlq = $"{queue}.dlq";

        await channel.ExchangeDeclareAsync(dlx, ExchangeType.Direct, durable: true, cancellationToken: ct);

        await channel.QueueDeclareAsync(dlq, durable: true, exclusive: false, autoDelete: false,
            arguments: dlqTtlMs is null
                ? null
                : new Dictionary<string, object?> { ["x-message-ttl"] = dlqTtlMs.Value },
            cancellationToken: ct);

        await channel.QueueBindAsync(dlq, dlx, routingKey: dlq, cancellationToken: ct);

        if (retryDelayMs is not null)
        {
            await channel.QueueDeclareAsync(RetryQueueOf(queue), durable: true, exclusive: false,
                autoDelete: false,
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
}