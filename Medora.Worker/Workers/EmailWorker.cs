using System.Text;
using System.Text.Json;
using Medora.Application.Messages;
using Medora.Application.UseCases.Communications;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Medora.Worker.Workers;

public class EmailWorker(
    ILogger<EmailWorker> logger,
    IServiceProvider serviceProvider,
    IConnection connection) : BackgroundService
{
    private const string WorkerKey = "[Worker][EmailWorker]";
    
    private const string QueueName = "email_queue";
    private const string DlxExchange = "email_dlx";
    private const string DlqQueue = "email_dlq";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("{WorkerKey} iniciado", WorkerKey);

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await QueueConfigAsync(channel, stoppingToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            await using var scope = serviceProvider.CreateAsyncScope();

            try
            {
                var body = ea.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);
                var message = JsonSerializer.Deserialize<SendEmailMessage>(json);

                if (message is null)
                {
                    logger.LogWarning("{WorkerKey} Mensagem vazia ou payload inválido. Descartando/DLQ", WorkerKey);
                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false,
                        cancellationToken: CancellationToken.None);
                    return;
                }

                var sendEmailUseCase = scope.ServiceProvider.GetRequiredService<SendEmailUseCase>();
                await sendEmailUseCase.SendEmail(message);

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, " {WorkerKey} Falha ao processar mensagem {DeliveryTag}. Enviando para DLQ", WorkerKey, ea.DeliveryTag);

                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false,
                    cancellationToken: CancellationToken.None);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("{WorkerKey} finalizando gracefull shutdown...", WorkerKey);
        }
    }

    private static async Task QueueConfigAsync(IChannel channel, CancellationToken ct)
    {
        await channel.ExchangeDeclareAsync(
            exchange: DlxExchange,
            type: ExchangeType.Direct,
            durable: true,
            cancellationToken: ct);

        await channel.QueueDeclareAsync(
            queue: DlqQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: ct);

        await channel.QueueBindAsync(
            queue: DlqQueue,
            exchange: DlxExchange,
            routingKey: DlqQueue,
            cancellationToken: ct);

        var arguments = new Dictionary<string, object?>
        {
            { "x-dead-letter-exchange", DlxExchange },
            { "x-dead-letter-routing-key", DlqQueue }
        };

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: arguments,
            cancellationToken: ct);
    }
}