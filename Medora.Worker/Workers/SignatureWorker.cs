using System.Text;
using System.Text.Json;
using Medora.Application.Messages;
using Medora.Application.UseCases.Signatures.SubmitSignature;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Medora.Worker.Workers;

public class SignatureWorker(ILogger<SignatureWorker> logger,IServiceProvider serviceProvider,IConnection connection) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Worker de assinatura iniciado");

        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await QueueConfig(channel);

        await channel.BasicQosAsync(0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());

            SignDocumentMessage? message;

            try
            {
                message = JsonSerializer.Deserialize<SignDocumentMessage>(json);
            }
            catch (JsonException exception)
            {
                logger.LogError(exception, "Mensagem de assinatura ilegível; descartada para a DLQ.");
                message = null;
            }

            if (message is null)
            {
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, stoppingToken);
                return;
            }

            using var scope = serviceProvider.CreateScope();

            try
            {
                var useCase = scope.ServiceProvider.GetRequiredService<SubmitSignatureUseCase>();

                await useCase.Execute(message.DocumentSignatureId, stoppingToken);

                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Erro ao submeter a assinatura {Id}", message.DocumentSignatureId);

                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(queue: SignatureQueues.Sign, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (TaskCanceledException)
        {
            logger.LogInformation("Worker de assinatura desligando...");
        }
    }

    private static async Task QueueConfig(IChannel channel)
    {
        await channel.ExchangeDeclareAsync(exchange: SignatureQueues.SignDlx, type: ExchangeType.Direct, durable: true);

        await channel.QueueDeclareAsync(queue: SignatureQueues.SignDlq, durable: true, exclusive: false, autoDelete: false);

        await channel.QueueBindAsync(
            queue: SignatureQueues.SignDlq,
            exchange: SignatureQueues.SignDlx,
            routingKey: SignatureQueues.SignDlq);

        var arguments = new Dictionary<string, object?>
        {
            { "x-dead-letter-exchange", SignatureQueues.SignDlx },
            { "x-dead-letter-routing-key", SignatureQueues.SignDlq }
        };

        await channel.QueueDeclareAsync(
            queue: SignatureQueues.Sign,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: arguments);
    }
}
