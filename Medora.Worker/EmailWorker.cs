using System.Text;
using System.Text.Json;
using Medora.Application.Messages;
using Medora.Application.UseCases.Communications;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Medora.Worker;

public class EmailWorker(
    ILogger<EmailWorker> logger, 
    IServiceProvider serviceProvider, 
    IConnection connection) : BackgroundService
{
    private const string QueueName = "email_queue";
    private const string DlxExchange = "email_dlx";
    private const string DlqQueue = "email_dlq";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("EmailWorker iniciado");

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        
        await ConfigureTopologyAsync(channel, stoppingToken);
        
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: stoppingToken);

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
                    logger.LogWarning("Mensagem vazia ou payload inválido. Descartando/DLQ");
                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: CancellationToken.None);
                    return;
                }

                var sendEmailUseCase = scope.ServiceProvider.GetRequiredService<SendEmailUseCase>();
                await sendEmailUseCase.SendEmail(message);

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Falha ao processar mensagem {DeliveryTag}. Enviando para DLQ", ea.DeliveryTag);
                
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: CancellationToken.None);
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
            logger.LogInformation("EmailWorker finalizando gracefull shutdown...");
        }
    }

    private static async Task ConfigureTopologyAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(
            exchange: DlxExchange, 
            type: ExchangeType.Direct, 
            durable: true, 
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: DlqQueue, 
            durable: true, 
            exclusive: false, 
            autoDelete: false, 
            arguments: null, 
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: DlqQueue, 
            exchange: DlxExchange, 
            routingKey: DlqQueue, 
            cancellationToken: cancellationToken);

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
            cancellationToken: cancellationToken);
    }
}